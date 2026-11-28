using System.Net;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using QC_Spot.Data;
using QC_Spot.Services;

namespace QC_Spot.Tests.Services;

internal sealed class ScriptedNeighborhoodInsightsHandler(params Func<HttpResponseMessage>[] responses) : HttpMessageHandler
{
    private int index;
    public int Calls { get; private set; }
    public List<string> RequestedUris { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Calls++;
        RequestedUris.Add(request.RequestUri?.ToString() ?? string.Empty);
        var response = responses[Math.Min(index++, responses.Length - 1)]();
        return Task.FromResult(response);
    }
}

internal sealed class TestNeighborhoodInsightsClient(Func<CancellationToken, Task<IReadOnlyList<NeighborhoodInsightFeedItem>?>> callback) : INeighborhoodInsightsClient
{
    public int Calls { get; private set; }

    public async Task<IReadOnlyList<NeighborhoodInsightFeedItem>?> GetInsightsAsync(CancellationToken cancellationToken)
    {
        Calls++;
        return await callback(cancellationToken);
    }
}

internal sealed class SqliteNeighborhoodInsightsFactory : IDbContextFactory<QcSpotDbContext>, IDisposable
{
    private readonly Microsoft.Data.Sqlite.SqliteConnection connection;
    private readonly DbContextOptions<QcSpotDbContext> options;

    public SqliteNeighborhoodInsightsFactory()
    {
        connection = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=:memory:");
        connection.Open();
        options = new DbContextOptionsBuilder<QcSpotDbContext>().UseSqlite(connection).Options;
        using var db = CreateDbContext();
        db.Database.EnsureCreated();
    }

    public QcSpotDbContext CreateDbContext() => new(options);

    public void Dispose() => connection.Dispose();
}

internal static class NeighborhoodInsightsTestData
{
    public const string Endpoint = "https://metro.example.test/api/history";

    public static string SampleJson => """
        [
          {"id":1,"neighborhood":" Clifton ","businessType":" Restaurant ","reportedCrimes":18,"buildingPermits":42,"safetyScore":33.375,"growthScore":71.2,"overallScore":63,"savedAtUtc":"2026-11-27T23:12:38.700267"},
          {"id":2,"neighborhood":"Downtown","businessType":"Retail","reportedCrimes":5,"buildingPermits":20,"safetyScore":88,"growthScore":65,"overallScore":82,"savedAtUtc":"2026-11-28T00:12:38.700267"},
          {"id":3,"neighborhood":" clifton ","businessType":"Cafe","reportedCrimes":12,"buildingPermits":30,"safetyScore":40,"growthScore":75,"overallScore":70,"savedAtUtc":"2026-11-28T01:12:38.700267"}
        ]
        """;

    public static Func<HttpResponseMessage> Json(string json, HttpStatusCode status = HttpStatusCode.OK) =>
        () => new HttpResponseMessage(status)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

    public static Func<HttpResponseMessage> Status(HttpStatusCode status) =>
        () => new HttpResponseMessage(status);

    public static Func<HttpResponseMessage> Unreachable() =>
        () => throw new HttpRequestException("simulated unreachable provider");

    public static NeighborhoodInsightsClient Client(HttpMessageHandler handler, TimeSpan? timeout = null) =>
        new(
            new HttpClient(handler) { Timeout = timeout ?? TimeSpan.FromSeconds(10) },
            Options.Create(new NeighborhoodInsightsOptions { BaseUrl = Endpoint }),
            NullLogger<NeighborhoodInsightsClient>.Instance);

    public static NeighborhoodInsightsCatalog Catalog(
        INeighborhoodInsightsClient client,
        NeighborhoodInsightsSnapshotStore? store = null) =>
        new(client, store ?? new NeighborhoodInsightsSnapshotStore(), TimeProvider.System,
            NullLogger<NeighborhoodInsightsCatalog>.Instance);
}
