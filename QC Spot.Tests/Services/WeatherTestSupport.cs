using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using QC_Spot.Models;
using QC_Spot.Services;

namespace QC_Spot.Tests.Services;

// Replays a queue of responses (or exceptions) and records every request's User-Agent.
internal sealed class ScriptedWeatherHandler(params Func<HttpResponseMessage>[] steps) : HttpMessageHandler
{
    private int index;
    public List<string> UserAgents { get; } = [];
    public int Calls => UserAgents.Count;

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        UserAgents.Add(request.Headers.TryGetValues("User-Agent", out var values) ? string.Join(" ", values) : string.Empty);
        var step = steps[Math.Min(index, steps.Length - 1)];
        index++;
        return Task.FromResult(step());
    }
}

internal static class WeatherTestData
{
    public const string UserAgent = "QC Spot (https://example.test/contact)";

    public static WeatherOptions Options(string contact = "https://example.test/contact") => new()
    {
        Endpoint = "https://weather.example.test/hourly",
        ApplicationName = "QC Spot",
        Contact = contact,
        RetryDelaySeconds = 0
    };

    public static WeatherFeedClient Client(HttpMessageHandler handler, WeatherOptions? options = null, TimeSpan? timeout = null) =>
        new(new HttpClient(handler) { Timeout = timeout ?? TimeSpan.FromSeconds(10) },
            Microsoft.Extensions.Options.Options.Create(options ?? Options()),
            NullLogger<WeatherFeedClient>.Instance);

    public static Func<HttpResponseMessage> Json(string body, HttpStatusCode status = HttpStatusCode.OK) =>
        () => new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/geo+json") };

    public static Func<HttpResponseMessage> Status(HttpStatusCode status) => () => new HttpResponseMessage(status);

    public static object Period(DateTimeOffset start, int temperature = 72, int? precipitation = 10, string? shortForecast = "Sunny", string unit = "F", DateTimeOffset? end = null) => new
    {
        startTime = start.ToString("yyyy-MM-ddTHH:mm:sszzz"),
        endTime = (end ?? start.AddHours(1)).ToString("yyyy-MM-ddTHH:mm:sszzz"),
        temperature,
        temperatureUnit = unit,
        probabilityOfPrecipitation = new { unitCode = "wmoUnit:percent", value = precipitation },
        shortForecast
    };

    public static string Forecast(params object[] periods) =>
        JsonSerializer.Serialize(new { properties = new { periods } });

    // 24 hourly periods starting at the given hour, all valid.
    public static string Day(DateTimeOffset firstHour, int precipitation = 10) =>
        Forecast(Enumerable.Range(0, 24).Select(hour => Period(firstHour.AddHours(hour), 60 + hour, precipitation, $"Hour {hour}")).ToArray());

    // A real future hour, because HomeGame.IsCompleted uses the real clock.
    public static DateTimeOffset NextDayHour()
    {
        var now = DateTimeOffset.UtcNow.AddDays(1);
        return new DateTimeOffset(now.Year, now.Month, now.Day, now.Hour, 0, 0, TimeSpan.Zero);
    }

    public static async Task<ScheduleHomeGameCatalog> GamesAsync(params (string id, DateTimeOffset start)[] games)
    {
        var catalog = new ScheduleHomeGameCatalog(new SeededHomeGameCatalog(), Array.Empty<IScheduleProviderClient>());
        await catalog.ApplySuccessfulSnapshotAsync(ScheduleProviders.Reds,
            games.Select(game => ScheduleTestData.Game(id: game.id, start: game.start)).ToList(),
            DateTimeOffset.UtcNow, CancellationToken.None);
        return catalog;
    }

    public static Guid GameId(string id) => HomeGameIdentity.Create(ScheduleProviders.Reds, id);
}

// Simulates Azure SQL being down: every attempt to open a context fails.
internal sealed class FailingDbContextFactory : Microsoft.EntityFrameworkCore.IDbContextFactory<QC_Spot.Data.QcSpotDbContext>
{
    public int Attempts { get; private set; }

    public QC_Spot.Data.QcSpotDbContext CreateDbContext()
    {
        Attempts++;
        throw new InvalidOperationException("database unavailable");
    }

    public Task<QC_Spot.Data.QcSpotDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
    {
        Attempts++;
        throw new InvalidOperationException("database unavailable");
    }
}
