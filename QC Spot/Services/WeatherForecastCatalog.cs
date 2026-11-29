using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using QC_Spot.Data;
using QC_Spot.Models;

namespace QC_Spot.Services;

// Holds the latest weather.gov hourly periods and matches them to games when a page reads them.
// Matching at read time means games loaded or rescheduled after a refresh get the right period
// without another provider call (CHK026). Per-game rows in Azure SQL cover the time between a
// restart and the first successful refresh (FR-017).
public sealed class WeatherForecastCatalog(
    IHomeGameCatalog games,
    WeatherFeedClient client,
    IDbContextFactory<QcSpotDbContext>? contextFactory = null,
    TimeProvider? timeProvider = null,
    ILogger<WeatherForecastCatalog>? logger = null,
    IOptions<WeatherOptions>? options = null) : IWeatherForecastProvider
{
    public static readonly TimeSpan MaxForecastAge = TimeSpan.FromHours(12);

    // The worker's timer and this throttle share one interval. The margin keeps a timer tick that
    // lands a few seconds "early" (relative to the recorded fetch time) from being skipped, which
    // would otherwise push every refresh to two intervals.
    private static readonly TimeSpan ThrottleMargin = TimeSpan.FromMinutes(1);

    private readonly object sync = new();
    private readonly TimeProvider clock = timeProvider ?? TimeProvider.System;
    private readonly TimeSpan refreshInterval = (options?.Value ?? new WeatherOptions()).RefreshInterval;
    private Dictionary<Guid, GameWeatherSnapshot> persisted = new();
    private volatile bool loaded;
    private IReadOnlyList<HourlyForecastPeriod>? periods;
    private DateTimeOffset? fetchedUtc;
    private bool lastRefreshFailed;

    // Page-request path: memory only. It never touches the database or weather.gov (FR-013).
    public WeatherForecast? GetForecast(Guid gameId)
    {
        var game = games.GetGames().FirstOrDefault(item => item.Id == gameId);
        // No kickoff time yet means no hour to forecast; the page shows "Forecast available closer to game day".
        if (game is null || !game.IsActive || game.IsCompleted || game.IsTimeTbd)
            return null;

        var now = clock.GetUtcNow();
        IReadOnlyList<HourlyForecastPeriod>? currentPeriods;
        DateTimeOffset? asOf;
        bool failed;
        GameWeatherSnapshot? saved;
        lock (sync)
        {
            currentPeriods = periods;
            asOf = fetchedUtc;
            failed = lastRefreshFailed;
            persisted.TryGetValue(gameId, out saved);
        }

        if (currentPeriods is not null && asOf is DateTimeOffset fetched)
        {
            var period = WeatherForecastMatcher.Match(currentPeriods, game.Start);
            if (period is null)
                return null; // FR-010: "Forecast available closer to game day"
            return Build(gameId, period.Temperature, period.TemperatureUnit, period.ProbabilityOfPrecipitation,
                period.ShortForecast, fetched, retained: failed, now);
        }

        // No refresh has succeeded since startup: use the saved row, labeled as retained,
        // only while its period still contains the game's current start (FR-023).
        if (saved is null)
            return null;
        var start = game.Start.ToUniversalTime();
        if (saved.ForecastStartUtc > start || start >= saved.ForecastEndUtc)
            return null;
        return Build(gameId, saved.Temperature, saved.TemperatureUnit, saved.ProbabilityOfPrecipitation,
            saved.ShortForecast, saved.LastUpdatedUtc, retained: true, now);
    }

    private static WeatherForecast Build(Guid gameId, int temperature, string unit, int precipitation, string shortForecast,
        DateTimeOffset asOf, bool retained, DateTimeOffset now)
    {
        // FR-023: a forecast older than 12 hours is never shown as current.
        if (now - asOf > MaxForecastAge)
            return new WeatherForecast { HomeGameId = gameId, IsUnavailable = true, ForecastAsOfUtc = asOf };

        return new WeatherForecast
        {
            HomeGameId = gameId,
            Summary = shortForecast,
            ShortForecast = shortForecast,
            Temperature = temperature,
            TemperatureUnit = unit,
            Precipitation = $"{precipitation}%",
            PrecipitationGuidance = WeatherForecastMatcher.PrecipitationGuidance(precipitation),
            ForecastAsOfUtc = asOf,
            IsRetained = retained
        };
    }

    // Loads saved forecasts once, asynchronously, from the background worker (never from a page request).
    // A database problem is logged and retried on the next refresh instead of breaking the page.
    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        if (loaded || contextFactory is null) return;
        try
        {
            await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
            var rows = await db.GameWeatherSnapshots.AsNoTracking().ToDictionaryAsync(item => item.HomeGameId, cancellationToken);
            lock (sync)
            {
                if (periods is null) persisted = rows; // a fresher in-memory forecast always wins
            }
            loaded = true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            logger?.LogWarning("Could not load saved weather forecasts: {ErrorType}", "database");
        }
    }

    public async Task RefreshAsync(CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
        var now = clock.GetUtcNow();
        lock (sync)
        {
            // FR-021: at most one successful refresh per interval (RefreshMinutes, 60 by default).
            if (fetchedUtc is DateTimeOffset previous && !lastRefreshFailed && now - previous < refreshInterval - ThrottleMargin)
                return;
        }

        var refreshed = await client.GetHourlyForecastAsync(cancellationToken);
        if (refreshed is null)
        {
            lock (sync) lastRefreshFailed = true;
            // The client already logged the provider failure at Warning; this is detail only.
            logger?.LogDebug("Keeping previous weather snapshot after {Provider} failure", WeatherProvider.Name);
            await TryRecordAsync(now, success: false, rows: null, cancellationToken);
            return;
        }

        // Save a row per active upcoming game so the forecast survives a restart.
        var rows = games.GetGames()
            .Where(game => game.IsActive && !game.IsCompleted && !game.IsTimeTbd)
            .Select(game => (game, period: WeatherForecastMatcher.Match(refreshed, game.Start)))
            .Where(item => item.period is not null)
            .ToDictionary(item => item.game.Id, item => new GameWeatherSnapshot
            {
                HomeGameId = item.game.Id,
                ForecastStartUtc = item.period!.StartUtc,
                ForecastEndUtc = item.period.EndUtc,
                Temperature = item.period.Temperature,
                TemperatureUnit = item.period.TemperatureUnit,
                ProbabilityOfPrecipitation = item.period.ProbabilityOfPrecipitation,
                ShortForecast = item.period.ShortForecast,
                PrecipitationGuidance = WeatherForecastMatcher.PrecipitationGuidance(item.period.ProbabilityOfPrecipitation),
                LastUpdatedUtc = now
            });

        // Publish to memory first, so a database problem can never hide a fresh forecast.
        lock (sync)
        {
            periods = refreshed;
            fetchedUtc = now;
            lastRefreshFailed = false;
            persisted = rows;
        }

        await TryRecordAsync(now, success: true, rows, cancellationToken);
    }

    private async Task TryRecordAsync(DateTimeOffset now, bool success, Dictionary<Guid, GameWeatherSnapshot>? rows, CancellationToken cancellationToken)
    {
        if (contextFactory is null)
            return;

        try
        {
            await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
            if (success && rows is not null)
            {
                // Forecast rows are derived data and never referenced by listings, so they are replaced wholesale.
                db.GameWeatherSnapshots.RemoveRange(db.GameWeatherSnapshots);
                db.GameWeatherSnapshots.AddRange(rows.Values);
            }

            var state = await db.WeatherRefreshStates.SingleOrDefaultAsync(item => item.Provider == WeatherProvider.Name, cancellationToken)
                ?? new WeatherRefreshState { Provider = WeatherProvider.Name };
            state.LastAttemptedUtc = now;
            if (success)
            {
                state.LastSuccessfulUtc = now;
                state.LastErrorCategory = null;
            }
            else
            {
                state.LastErrorCategory = "provider-failure";
            }
            if (db.Entry(state).State == EntityState.Detached) db.WeatherRefreshStates.Add(state);
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            logger?.LogWarning("Could not save weather refresh to the database: {ErrorType}", "database");
        }
    }
}

public sealed class WeatherRefreshWorker(
    WeatherForecastCatalog catalog,
    IOptions<WeatherOptions> options,
    ILogger<WeatherRefreshWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(options.Value.RefreshInterval);
        try
        {
            // Load saved forecasts off the request path before the first refresh.
            await catalog.LoadAsync(stoppingToken);
            do
            {
                try
                {
                    await catalog.RefreshAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    logger.LogWarning("Weather refresh failed with {ErrorType}; keeping previous snapshot", ex.GetType().Name);
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // CHK030: clean shutdown, no error log.
        }
    }
}
