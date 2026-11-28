using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using QC_Spot.Data;
using QC_Spot.Pages;
using QC_Spot.Services;

namespace QC_Spot.Tests.Services;

[TestClass]
public sealed class NeighborhoodInsightsConvergenceTests
{
    [TestMethod]
    public void T043_NeighborhoodSectionIsBelowAvailableParking()
    {
        var page = ReadHomePage();
        var parking = page.IndexOf("id=\"spots-heading\"", StringComparison.Ordinal);
        var insights = page.IndexOf("id=\"neighborhood-insights-heading\"", StringComparison.Ordinal);

        Assert.IsTrue(parking >= 0 && insights > parking);
    }

    [TestMethod]
    public void T044_PageContainsAttributionEasternTimeAndOneDecimalFormatting()
    {
        var page = ReadHomePage();

        StringAssert.Contains(page, "Source: Metro Biz Advisor");
        StringAssert.Contains(page, "ToString(\"0.0\")");
        StringAssert.Contains(page, "NeighborhoodInsightsUpdatedAtEastern");
    }

    [TestMethod]
    public void T045_StaleMessageUsesLastUpdatedEasternTime()
    {
        var page = ReadHomePage();

        StringAssert.Contains(page, "Last updated @Model.NeighborhoodInsightsUpdatedAtEastern");
        StringAssert.Contains(page, "role=\"status\"");
    }

    [TestMethod]
    public void T046_PageGetDoesNotLoadPersistence()
    {
        var marketplace = new QcSpotMarketplace(new InMemoryQcSpotStore(new SeededHomeGameCatalog()), new SeededHomeGameCatalog(), NullLogger<QcSpotMarketplace>.Instance);
        var factory = new CountingNeighborhoodInsightsFactory();
        var catalog = new NeighborhoodInsightsCatalog(
            new TestNeighborhoodInsightsClient(_ => throw new AssertFailedException("provider must not be called")),
            new NeighborhoodInsightsSnapshotStore(factory),
            TimeProvider.System,
            NullLogger<NeighborhoodInsightsCatalog>.Instance);
        var model = new IndexModel(marketplace, new FakeAddressGeocoder(), catalog);

        model.OnGet();

        Assert.AreEqual(0, factory.Calls);
    }

    [TestMethod]
    public void T047_LogMessagesUseRequiredLifecycleEventsAndSafeFields()
    {
        var logger = new RecordingLogger<NeighborhoodInsightsCatalog>();
        var client = new TestNeighborhoodInsightsClient(_ => Task.FromResult<IReadOnlyList<NeighborhoodInsightFeedItem>?>(null));
        var catalog = new NeighborhoodInsightsCatalog(client, new NeighborhoodInsightsSnapshotStore(), TimeProvider.System, logger);

        catalog.RefreshAsync().GetAwaiter().GetResult();

        var unavailable = logger.Messages.Single(message => message.Contains("DataUnavailable", StringComparison.Ordinal));
        CollectionAssert.Contains(logger.Fields, "provider");
        CollectionAssert.Contains(logger.Fields, "eventCategory");
        CollectionAssert.Contains(logger.Fields, "errorCategory");
        Assert.IsFalse(unavailable.Contains("http", StringComparison.OrdinalIgnoreCase));
    }

    [TestMethod]
    public async Task T048_WorkerLoadsPersistedDataBeforeRefreshing()
    {
        var client = new TestNeighborhoodInsightsClient(_ =>
            Task.FromResult<IReadOnlyList<NeighborhoodInsightFeedItem>?>([]));
        using var factory = new SqliteNeighborhoodInsightsFactory();
        await using (var db = factory.CreateDbContext())
        {
            db.NeighborhoodInsightSnapshots.Add(new QC_Spot.Models.NeighborhoodInsightSnapshot
            {
                Id = 11,
                Neighborhood = "Clifton",
                BusinessType = "Restaurant",
                SavedAtUtc = DateTimeOffset.UtcNow,
                SnapshotUpdatedAtUtc = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync();
        }

        var catalog = new NeighborhoodInsightsCatalog(client, new NeighborhoodInsightsSnapshotStore(factory), TimeProvider.System, NullLogger<NeighborhoodInsightsCatalog>.Instance);
        await catalog.LoadAsync();

        Assert.AreEqual("Clifton", catalog.Current.Items.Single().Neighborhood);
        Assert.AreEqual(0, client.Calls);
    }

    private static string ReadHomePage()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../QC Spot"));
        return File.ReadAllText(Path.Combine(root, "Pages", "Index.cshtml"));
    }
}

internal sealed class CountingNeighborhoodInsightsFactory : Microsoft.EntityFrameworkCore.IDbContextFactory<QcSpotDbContext>
{
    public int Calls { get; private set; }
    public QcSpotDbContext CreateDbContext() { Calls++; throw new InvalidOperationException("unexpected persistence access"); }
    public Task<QcSpotDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default) { Calls++; throw new InvalidOperationException("unexpected persistence access"); }
}

internal sealed class RecordingLogger<T> : ILogger<T>
{
    public List<string> Messages { get; } = [];
    public List<string> Fields { get; } = [];
    public IDisposable BeginScope<TState>(TState state) where TState : notnull => NullLogger.Instance.BeginScope(state);
    public bool IsEnabled(LogLevel logLevel) => true;
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        Messages.Add(formatter(state, exception));
        if (state is IEnumerable<KeyValuePair<string, object?>> values)
            Fields.AddRange(values.Select(value => value.Key).Where(key => key != "{OriginalFormat}"));
    }
}
