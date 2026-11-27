using System.Net;
using System.Net.Http;
using System.Text;
using Microsoft.EntityFrameworkCore;
using QC_Spot.Data;
using QC_Spot.Models;
using QC_Spot.Services;

namespace QC_Spot.Tests.Services;

internal sealed class FakeScheduleProvider(string provider, Func<int, Task<IReadOnlyList<ExternalGame>>> handler) : IScheduleProviderClient
{
    private int calls;

    public string Provider => provider;
    public int Calls => calls;

    public Task<IReadOnlyList<ExternalGame>> GetGamesAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref calls);
        cancellationToken.ThrowIfCancellationRequested();
        return handler(calls);
    }
}

internal sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
{
    public DateTimeOffset Current { get; set; } = utcNow;
    public override DateTimeOffset GetUtcNow() => Current;
}

internal sealed class TestDbContextFactory(DbContextOptions<QcSpotDbContext> options) : IDbContextFactory<QcSpotDbContext>
{
    public QcSpotDbContext CreateDbContext() => new(options);
    public Task<QcSpotDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default) => Task.FromResult(new QcSpotDbContext(options));
}

internal sealed class StubHttpMessageHandler(string response, HttpStatusCode statusCode = HttpStatusCode.OK) : HttpMessageHandler
{
    public int Calls { get; private set; }
    public Uri? RequestUri { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Calls++;
        RequestUri = request.RequestUri;
        return Task.FromResult(new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(response, Encoding.UTF8, "application/json")
        });
    }
}

internal static class ScheduleTestData
{
    public static ExternalGame Game(string provider = ScheduleProviders.Reds, string id = "1", DateTimeOffset? start = null, bool home = true) =>
        new(provider, id, Team.Reds, "Pittsburgh Pirates", start ?? DateTimeOffset.UtcNow.AddDays(1), "Great American Ball Park", home);

    public static QcSpotDbContext CreateSqlite(string databaseName)
    {
        var options = new DbContextOptionsBuilder<QcSpotDbContext>()
            .UseSqlite($"Data Source=file:{databaseName}?mode=memory&cache=shared")
            .Options;
        var db = new QcSpotDbContext(options);
        db.Database.EnsureCreated();
        return db;
    }
}
