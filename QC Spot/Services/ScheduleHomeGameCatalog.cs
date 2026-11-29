using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using QC_Spot.Data;
using QC_Spot.Models;

namespace QC_Spot.Services;

public sealed class ScheduleHomeGameCatalog(
    SeededHomeGameCatalog legacyCatalog,
    IEnumerable<IScheduleProviderClient> providerClients,
    IDbContextFactory<QcSpotDbContext>? contextFactory = null,
    TimeProvider? timeProvider = null,
    ILogger<ScheduleHomeGameCatalog>? logger = null) : IHomeGameCatalog, IHomeGameSnapshotUpdater
{
    private readonly object sync = new();
    // Seeded games are kept only so existing parking listings still resolve their IDs (FR-017, FR-020).
    // They are retired (inactive) so the home page shows real provider schedules only (FR-001).
    private readonly ConcurrentDictionary<Guid, HomeGame> games = new(legacyCatalog.GetGames().ToDictionary(
        item => item.Id,
        item => new HomeGame
        {
            Id = item.Id,
            Team = item.Team,
            Opponent = item.Opponent,
            Start = item.Start,
            Stadium = item.Stadium,
            Source = item.Source,
            SourceGameId = item.SourceGameId,
            LastUpdated = item.LastUpdated,
            IsActive = false
        }));
    private readonly ConcurrentDictionary<string, DateTimeOffset> lastUpdated = new();
    private IReadOnlyList<IScheduleProviderClient> providers = providerClients.ToList();
    private bool persistedSnapshotsLoaded;
    private readonly TimeProvider clock = timeProvider ?? TimeProvider.System;

    public void SetProviders(IEnumerable<IScheduleProviderClient> clients) => providers = clients.ToList();

    public IReadOnlyList<HomeGame> GetGames()
    {
        EnsurePersistedSnapshotsLoaded();
        lock (sync) return games.Values.ToList();
    }

    private void EnsurePersistedSnapshotsLoaded()
    {
        if (persistedSnapshotsLoaded || contextFactory is null)
            return;

        lock (sync)
        {
            if (persistedSnapshotsLoaded)
                return;

            using var db = contextFactory.CreateDbContext();
            foreach (var snapshot in db.ScheduleSnapshots.AsNoTracking())
            {
                if (!games.TryGetValue(snapshot.Id, out var game))
                {
                    game = new HomeGame { Id = snapshot.Id, Source = snapshot.Source, SourceGameId = snapshot.SourceGameId };
                    games[snapshot.Id] = game;
                }

                game.Team = snapshot.Team;
                game.Opponent = snapshot.Opponent;
                game.Start = snapshot.Start;
                game.Stadium = snapshot.Stadium;
                game.IsActive = snapshot.IsActive;
                game.IsTimeTbd = snapshot.IsTimeTbd;
                game.LastUpdated = snapshot.LastUpdated;
                game.IsStale = clock.GetUtcNow() - snapshot.LastUpdated > TimeSpan.FromHours(24);
            }

            foreach (var state in db.ProviderRefreshStates.AsNoTracking())
            {
                if (state.LastSuccessfulUtc is DateTimeOffset successful)
                    lastUpdated[state.Provider] = successful;
            }

            persistedSnapshotsLoaded = true;
        }
    }

    public async Task RefreshAsync(CancellationToken cancellationToken)
    {
        EnsurePersistedSnapshotsLoaded();
        var now = clock.GetUtcNow();
        foreach (var provider in providers)
        {
            if (lastUpdated.TryGetValue(provider.Provider, out var previous) && now - previous < TimeSpan.FromMinutes(15))
                continue;

            try
            {
                IReadOnlyList<ExternalGame>? refreshed = null;
                for (var attempt = 1; attempt <= 2 && refreshed is null; attempt++)
                {
                    try
                    {
                        refreshed = await provider.GetGamesAsync(now, cancellationToken);
                    }
                    catch (Exception ex) when (attempt == 1 && !cancellationToken.IsCancellationRequested && IsTransient(ex))
                    {
                        logger?.LogWarning("Schedule provider {Provider} attempt {Attempt} failed with {ErrorType}; retrying once",
                            provider.Provider, attempt, ex.GetType().Name);
                    }
                }
                if (refreshed is not null)
                    await ApplySuccessfulSnapshotAsync(provider.Provider, refreshed, now, cancellationToken);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                // A failed provider keeps its last successful snapshot and does not stop the other providers.
                logger?.LogWarning("Schedule provider {Provider} refresh failed with {ErrorType}; keeping the previous snapshot",
                    provider.Provider, ex.GetType().Name);
                await RecordFailureAsync(provider.Provider, now, ex.GetType().Name);
            }
        }
    }

    private static bool IsTransient(Exception ex) => ex is HttpRequestException or TaskCanceledException or JsonException;

    // Records the failure for diagnostics; only the error type is stored (no URLs, payloads, or credentials).
    private async Task RecordFailureAsync(string provider, DateTimeOffset now, string errorType)
    {
        if (contextFactory is null)
            return;
        try
        {
            await using var db = await contextFactory.CreateDbContextAsync();
            var state = await db.ProviderRefreshStates.SingleOrDefaultAsync(item => item.Provider == provider)
                ?? new ProviderRefreshState { Provider = provider };
            state.LastAttemptedUtc = now;
            state.LastError = errorType;
            if (db.Entry(state).State == EntityState.Detached) db.ProviderRefreshStates.Add(state);
            await db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger?.LogWarning("Could not record refresh failure for {Provider}: {ErrorType}", provider, ex.GetType().Name);
        }
    }

    public async Task ApplySuccessfulSnapshotAsync(string provider, IReadOnlyList<ExternalGame> externalGames, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var incoming = ScheduleFeed.Deduplicate(externalGames);
        var incomingIds = incoming.Select(item => HomeGameIdentity.Create(item.Provider, item.SourceGameId)).ToHashSet();
        lock (sync)
        {
            foreach (var game in games.Values.Where(item => item.Source == provider && !incomingIds.Contains(item.Id)))
                game.IsActive = false;

            foreach (var item in incoming)
            {
                var id = HomeGameIdentity.Create(item.Provider, item.SourceGameId);
                if (!games.TryGetValue(id, out var game))
                {
                    game = new HomeGame { Id = id, Source = item.Provider, SourceGameId = item.SourceGameId };
                    games[id] = game;
                }
                game.Team = item.Team;
                game.Opponent = item.Opponent;
                game.Start = item.Start.ToUniversalTime();
                game.Stadium = item.Stadium;
                game.IsActive = item.IsHome && !item.IsCanceled;
                game.IsTimeTbd = item.IsTimeTbd;
                game.LastUpdated = now;
                game.IsStale = false;
            }
        }

        lastUpdated[provider] = now;
        if (contextFactory is not null)
        {
            await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
            var existing = await db.ScheduleSnapshots.Where(item => item.Source == provider).ToListAsync(cancellationToken);
            var byKey = existing.ToDictionary(item => item.SourceGameId, StringComparer.Ordinal);
            foreach (var item in incoming)
            {
                if (!byKey.TryGetValue(item.SourceGameId, out var row))
                {
                    row = new ScheduleSnapshot { Id = HomeGameIdentity.Create(item.Provider, item.SourceGameId), Source = item.Provider, SourceGameId = item.SourceGameId };
                    db.ScheduleSnapshots.Add(row);
                }
                row.Team = item.Team; row.Opponent = item.Opponent; row.Start = item.Start.ToUniversalTime(); row.Stadium = item.Stadium; row.IsHome = item.IsHome; row.IsCanceled = item.IsCanceled; row.IsTimeTbd = item.IsTimeTbd; row.IsActive = item.IsHome && !item.IsCanceled; row.LastUpdated = now;
            }
            foreach (var row in existing.Where(row => !incomingIds.Contains(row.Id))) row.IsActive = false;
            var state = await db.ProviderRefreshStates.SingleOrDefaultAsync(item => item.Provider == provider, cancellationToken) ?? new ProviderRefreshState { Provider = provider };
            state.LastAttemptedUtc = now; state.LastSuccessfulUtc = now; state.LastError = null;
            if (db.Entry(state).State == EntityState.Detached) db.ProviderRefreshStates.Add(state);
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    public void MarkStale(DateTimeOffset now)
    {
        lock (sync)
        {
            foreach (var game in games.Values)
                game.IsStale = now - game.LastUpdated > TimeSpan.FromHours(24);
        }
    }
}
