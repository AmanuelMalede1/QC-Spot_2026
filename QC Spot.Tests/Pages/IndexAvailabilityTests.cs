using Microsoft.Extensions.Logging.Abstractions;
using QC_Spot.Pages;
using QC_Spot.Services;

namespace QC_Spot.Tests.Pages;

[TestClass]
public sealed class IndexAvailabilityTests
{
    [TestMethod]
    public void HomePageUsesDistanceOrderedOpenSpots()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var game = catalog.GetGames()[0];
        marketplace.TryCreateListing("Far", "Far St", 1, 2m, game.Id, 20m, out _);
        marketplace.TryCreateListing("Near", "Near St", 1, .2m, game.Id, 20m, out _);
        var model = new IndexModel(marketplace);

        model.OnGet();

        Assert.AreEqual("Near St", model.OpenSpots[0].Address);
        Assert.AreEqual(2, model.OpenCount(game.Id));
    }
}
