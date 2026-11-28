using Microsoft.Extensions.Logging.Abstractions;
using QC_Spot.Models;
using QC_Spot.Pages;
using QC_Spot.Services;
using QC_Spot.Tests.Services;

namespace QC_Spot.Tests.Pages;

[TestClass]
public sealed class IndexGameScheduleTests
{
    [TestMethod]
    public void HomePageUsesNormalizedScheduleFieldsWithoutProviderCalls()
    {
        var legacy = new SeededHomeGameCatalog();
        var provider = new FakeScheduleProvider(ScheduleProviders.Reds, _ => throw new InvalidOperationException("must not be called by page"));
        var catalog = new ScheduleHomeGameCatalog(legacy, new[] { provider });
        var game = new ExternalGame(ScheduleProviders.Reds, "page-1", Team.Reds, "Chicago Cubs", DateTimeOffset.UtcNow.AddDays(1), "Great American Ball Park", true);
        catalog.ApplySuccessfulSnapshotAsync(ScheduleProviders.Reds, new[] { game }, DateTimeOffset.UtcNow, CancellationToken.None).GetAwaiter().GetResult();
        var store = new InMemoryQcSpotStore(catalog);
        var model = new IndexModel(new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance), new FakeAddressGeocoder());

        model.OnGet();

        Assert.IsTrue(model.UpcomingGames.Any(item => item.Opponent == "Chicago Cubs" && item.Stadium == "Great American Ball Park"));
        Assert.AreEqual(0, provider.Calls);
    }
}
