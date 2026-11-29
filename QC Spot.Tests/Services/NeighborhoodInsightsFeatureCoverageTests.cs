using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using QC_Spot.Data;
using QC_Spot.Services;

namespace QC_Spot.Tests.Services;

[TestClass]
public sealed class NeighborhoodInsightsClientCoverageTests
{
    [TestMethod]
    public async Task T012_UsesSavedJsonAndConfiguredEndpointWithoutCallingRealApi()
    {
        var handler = new ScriptedNeighborhoodInsightsHandler(NeighborhoodInsightsTestData.Json(NeighborhoodInsightsTestData.SampleJson));
        var client = NeighborhoodInsightsTestData.Client(handler);

        var rows = await client.GetInsightsAsync(CancellationToken.None);

        Assert.IsNotNull(rows);
        Assert.AreEqual(1, handler.Calls);
        Assert.AreEqual(NeighborhoodInsightsTestData.Endpoint, handler.RequestedUris[0]);
        Assert.AreEqual("Clifton", rows[0].Neighborhood);
    }

    [TestMethod]
    public async Task T013_RetriesTransientProviderFailureExactlyOnce()
    {
        var handler = new ScriptedNeighborhoodInsightsHandler(
            NeighborhoodInsightsTestData.Status(HttpStatusCode.ServiceUnavailable),
            NeighborhoodInsightsTestData.Json(NeighborhoodInsightsTestData.SampleJson));

        var rows = await NeighborhoodInsightsTestData.Client(handler).GetInsightsAsync(CancellationToken.None);

        Assert.IsNotNull(rows);
        Assert.AreEqual(2, handler.Calls);
    }

    [TestMethod]
    public async Task T014_DoesNotRetryCallerCancellation()
    {
        var handler = new ScriptedNeighborhoodInsightsHandler(NeighborhoodInsightsTestData.Unreachable());
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(() => NeighborhoodInsightsTestData.Client(handler).GetInsightsAsync(cancellation.Token));
        Assert.AreEqual(0, handler.Calls);
    }

    [TestMethod]
    public async Task T015_UnreachableFeedReturnsUnavailableWithoutRealNetworkAccess()
    {
        var handler = new ScriptedNeighborhoodInsightsHandler(
            NeighborhoodInsightsTestData.Unreachable(),
            NeighborhoodInsightsTestData.Unreachable());

        var rows = await NeighborhoodInsightsTestData.Client(handler).GetInsightsAsync(CancellationToken.None);

        Assert.IsNull(rows);
        Assert.AreEqual(2, handler.Calls);
    }
}

[TestClass]
public sealed class NeighborhoodInsightsCatalogCoverageTests
{
    [TestMethod]
    public async Task T023_ValidEmptyFeedPublishesAnAvailableEmptySnapshot()
    {
        var client = new TestNeighborhoodInsightsClient(_ => Task.FromResult<IReadOnlyList<NeighborhoodInsightFeedItem>?>([]));
        var catalog = NeighborhoodInsightsTestData.Catalog(client);

        await catalog.RefreshAsync();

        Assert.IsTrue(catalog.Current.HasSnapshot);
        Assert.IsFalse(catalog.Current.IsStale);
        Assert.AreEqual(0, catalog.Current.Items.Count);
    }

    [TestMethod]
    public async Task T024_UnreachableFeedProducesUnavailableState()
    {
        var client = new TestNeighborhoodInsightsClient(_ => Task.FromResult<IReadOnlyList<NeighborhoodInsightFeedItem>?>(null));
        var catalog = NeighborhoodInsightsTestData.Catalog(client);

        await catalog.RefreshAsync();

        Assert.IsFalse(catalog.Current.HasSnapshot);
        Assert.IsFalse(catalog.Current.IsStale);
        Assert.AreEqual(0, catalog.Current.Items.Count);
    }

    [TestMethod]
    public async Task T025_FailedRefreshRetainsPreviousRowsAsStale()
    {
        var first = new[] { new NeighborhoodInsightFeedItem(1, "Clifton", "Restaurant", 1, 2, 70, 60, 65, DateTimeOffset.UtcNow) };
        var responses = new Queue<IReadOnlyList<NeighborhoodInsightFeedItem>?>([first, null]);
        var client = new TestNeighborhoodInsightsClient(_ => Task.FromResult(responses.Dequeue()));
        var catalog = NeighborhoodInsightsTestData.Catalog(client);

        await catalog.RefreshAsync();
        await catalog.RefreshAsync();

        Assert.IsTrue(catalog.Current.HasSnapshot);
        Assert.IsTrue(catalog.Current.IsStale);
        Assert.AreEqual("Clifton", catalog.Current.Items.Single().Neighborhood);
    }

    [TestMethod]
    public async Task T026_ConcurrentRefreshUsesOnlyOneProviderCall()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var client = new TestNeighborhoodInsightsClient(async cancellationToken =>
        {
            entered.SetResult();
            await release.Task.WaitAsync(cancellationToken);
            return Array.Empty<NeighborhoodInsightFeedItem>();
        });
        var catalog = NeighborhoodInsightsTestData.Catalog(client);
        var first = catalog.RefreshAsync();
        await entered.Task;
        var second = catalog.RefreshAsync();
        release.SetResult();
        await Task.WhenAll(first, second);

        Assert.AreEqual(1, client.Calls);
    }

    [TestMethod]
    public async Task T027_PublishesRowsBeforePersistenceFailure()
    {
        var row = new NeighborhoodInsightFeedItem(1, "Clifton", "Restaurant", 1, 2, 70, 60, 65, DateTimeOffset.UtcNow);
        var client = new TestNeighborhoodInsightsClient(_ => Task.FromResult<IReadOnlyList<NeighborhoodInsightFeedItem>?>([row]));
        var factory = new FailingNeighborhoodInsightsFactory();
        var catalog = new NeighborhoodInsightsCatalog(client, new NeighborhoodInsightsSnapshotStore(factory), TimeProvider.System, NullLogger<NeighborhoodInsightsCatalog>.Instance);

        await catalog.RefreshAsync();

        Assert.AreEqual("Clifton", catalog.Current.Items.Single().Neighborhood);
        Assert.IsFalse(catalog.Current.IsStale);
    }

    [TestMethod]
    public async Task FailedRefreshPersistsLastAttemptAndError()
    {
        using var factory = new SqliteNeighborhoodInsightsFactory();
        var client = new TestNeighborhoodInsightsClient(_ => Task.FromResult<IReadOnlyList<NeighborhoodInsightFeedItem>?>(null));
        var catalog = new NeighborhoodInsightsCatalog(client, new NeighborhoodInsightsSnapshotStore(factory), TimeProvider.System, NullLogger<NeighborhoodInsightsCatalog>.Instance);

        await catalog.RefreshAsync();

        await using var db = factory.CreateDbContext();
        var saved = db.NeighborhoodInsightRefreshStates.Single();
        Assert.AreEqual(NeighborhoodInsightsOptions.ProviderName, saved.Provider);
        Assert.AreEqual("provider-unavailable", saved.LastErrorCategory);
        Assert.IsNotNull(saved.LastAttemptedUtc);
    }

    [TestMethod]
    public async Task FailedSnapshotLoadCanBeRetried()
    {
        using var factory = new SqliteNeighborhoodInsightsFactory();
        await using (var db = factory.CreateDbContext())
        {
            db.NeighborhoodInsightSnapshots.Add(new QC_Spot.Models.NeighborhoodInsightSnapshot
            {
                Id = 1,
                Neighborhood = "Clifton",
                BusinessType = "Restaurant",
                ReportedCrimes = 2,
                BuildingPermits = 3,
                SafetyScore = 80,
                GrowthScore = 70,
                OverallScore = 75,
                SavedAtUtc = DateTimeOffset.UtcNow,
                SnapshotUpdatedAtUtc = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync();
        }

        var client = new TestNeighborhoodInsightsClient(_ => throw new AssertFailedException("provider must not be called"));
        var store = new NeighborhoodInsightsSnapshotStore(new FailOnceNeighborhoodInsightsFactory(factory));
        var catalog = new NeighborhoodInsightsCatalog(client, store, TimeProvider.System, NullLogger<NeighborhoodInsightsCatalog>.Instance);

        await Assert.ThrowsAsync<InvalidOperationException>(() => catalog.LoadAsync());
        Assert.IsFalse(catalog.Current.HasSnapshot);

        await catalog.LoadAsync();

        Assert.AreEqual("Clifton", catalog.Current.Items.Single().Neighborhood);
    }
}

[TestClass]
public sealed class NeighborhoodInsightsContractCoverageTests
{
    [TestMethod]
    public void T006_JsonSchemaDisallowsAdditionalPropertiesAndConstrainsScores()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../QC Spot"));
        var schema = File.ReadAllText(Path.Combine(root, "wwwroot", "schemas", "neighborhood-insights.json"));
        using var document = JsonDocument.Parse(schema);
        var properties = document.RootElement.GetProperty("properties").GetProperty("items").GetProperty("items").GetProperty("properties");

        Assert.IsFalse(document.RootElement.GetProperty("additionalProperties").GetBoolean());
        Assert.AreEqual(0, properties.GetProperty("overallScore").GetProperty("minimum").GetDecimal());
        Assert.AreEqual(100, properties.GetProperty("overallScore").GetProperty("maximum").GetDecimal());
    }

    [TestMethod]
    public void T007_ParkingPageContainsAccessibleResponsiveNeighborhoodTable()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../QC Spot"));
        var page = File.ReadAllText(Path.Combine(root, "Pages", "Parking.cshtml"));

        StringAssert.Contains(page, "neighborhood-insights-heading");
        StringAssert.Contains(page, "table-responsive");
        StringAssert.Contains(page, "scope=\"col\"");
        StringAssert.Contains(page, "role=\"status\"");
    }

    [TestMethod]
    public void T020_LocalJsonProjectionIsLinkedForDevelopersAndProviderEndpointIsNeverShown()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../QC Spot"));
        var page = File.ReadAllText(Path.Combine(root, "Pages", "Parking.cshtml"));
        var layout = File.ReadAllText(Path.Combine(root, "Pages", "Shared", "_Layout.cshtml"));
        var program = File.ReadAllText(Path.Combine(root, "Program.cs"));

        // Feature 007: the JSON feed is developer-facing, so it is linked from the footer, not the fan-facing table.
        StringAssert.Contains(layout, "href=\"/neighborhood-insights.json\"");
        Assert.IsFalse(page.Contains(">JSON</a>", StringComparison.Ordinal));
        StringAssert.Contains(program, "app.MapGet(\"/neighborhood-insights.json\"");
        Assert.IsFalse(page.Contains("metro-biz-advisor", StringComparison.OrdinalIgnoreCase));
    }

    [TestMethod]
    public void T032_OptionsUseConfiguredRefreshIntervalAndFixedRetryDelay()
    {
        var options = new NeighborhoodInsightsOptions { RefreshMinutes = 7 };

        Assert.AreEqual(TimeSpan.FromMinutes(7), options.RefreshInterval);
        Assert.AreEqual(TimeSpan.FromSeconds(2), NeighborhoodInsightsOptions.RetryDelay);
    }

    [TestMethod]
    public void DefaultTimeoutAllowsASleepingProviderToWake()
    {
        Assert.AreEqual(TimeSpan.FromSeconds(30), new NeighborhoodInsightsOptions().Timeout);
    }

    [TestMethod]
    public void WorkerRetriesSoonerWhenDataIsMissingOrStale()
    {
        var options = new NeighborhoodInsightsOptions { RefreshMinutes = 60, FailureRetryMinutes = 5 };
        var fresh = new NeighborhoodInsightsView([], DateTimeOffset.UtcNow, IsStale: false, HasSnapshot: true);
        var stale = fresh with { IsStale = true };
        var missing = new NeighborhoodInsightsView([], null, IsStale: false, HasSnapshot: false);

        Assert.AreEqual(TimeSpan.FromMinutes(60), NeighborhoodInsightsRefreshWorker.NextDelay(fresh, options));
        Assert.AreEqual(TimeSpan.FromMinutes(5), NeighborhoodInsightsRefreshWorker.NextDelay(stale, options));
        Assert.AreEqual(TimeSpan.FromMinutes(5), NeighborhoodInsightsRefreshWorker.NextDelay(missing, options));
    }

    [TestMethod]
    public void FailureRetryIsNeverLongerThanTheRefreshInterval()
    {
        var options = new NeighborhoodInsightsOptions { RefreshMinutes = 3, FailureRetryMinutes = 10 };

        Assert.AreEqual(TimeSpan.FromMinutes(3), options.FailureRetryInterval);
    }

    [TestMethod]
    public async Task T033_PersistedRowsLoadWithoutProviderCallOrPrivateFields()
    {
        using var factory = new SqliteNeighborhoodInsightsFactory();
        await using (var db = factory.CreateDbContext())
        {
            db.NeighborhoodInsightSnapshots.Add(new QC_Spot.Models.NeighborhoodInsightSnapshot
            {
                Id = 1,
                Neighborhood = "Clifton",
                BusinessType = "Restaurant",
                ReportedCrimes = 2,
                BuildingPermits = 3,
                SafetyScore = 80,
                GrowthScore = 70,
                OverallScore = 75,
                SavedAtUtc = DateTimeOffset.UtcNow,
                SnapshotUpdatedAtUtc = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync();
        }

        var client = new TestNeighborhoodInsightsClient(_ => throw new AssertFailedException("provider must not be called"));
        var catalog = new NeighborhoodInsightsCatalog(client, new NeighborhoodInsightsSnapshotStore(factory), TimeProvider.System, NullLogger<NeighborhoodInsightsCatalog>.Instance);
        await catalog.LoadAsync();

        Assert.AreEqual("Clifton", catalog.Current.Items.Single().Neighborhood);
        Assert.IsFalse(catalog.Current.Items.Single().GetType().GetProperties().Any(property => property.Name.Contains("Host", StringComparison.OrdinalIgnoreCase)));
    }
}

internal sealed class FailingNeighborhoodInsightsFactory : Microsoft.EntityFrameworkCore.IDbContextFactory<QcSpotDbContext>
{
    public QcSpotDbContext CreateDbContext() => throw new InvalidOperationException("database unavailable");
    public Task<QcSpotDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default) => throw new InvalidOperationException("database unavailable");
}

internal sealed class FailOnceNeighborhoodInsightsFactory(Microsoft.EntityFrameworkCore.IDbContextFactory<QcSpotDbContext> inner) : Microsoft.EntityFrameworkCore.IDbContextFactory<QcSpotDbContext>
{
    private bool failed;

    public QcSpotDbContext CreateDbContext()
    {
        if (!failed)
        {
            failed = true;
            throw new InvalidOperationException("database unavailable");
        }

        return inner.CreateDbContext();
    }
}
