using Microsoft.Extensions.Logging.Abstractions;
using QC_Spot.Services;

namespace QC_Spot.Tests.Services;

[TestClass]
public sealed class QcSpotMarketplaceSortingTests
{
    [TestMethod]
    public void PriceLowToHighUsesWalkingDistanceGameStartAndListingIdTieBreakers()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var game = catalog.GetGames()[0];
        marketplace.TryCreateListing("Far", "Far St", 1, 2m, game.Id, 10m, out _);
        marketplace.TryCreateListing("Near", "Near St", 1, .2m, game.Id, 10m, out _);
        marketplace.TryCreateListing("Expensive", "Expensive St", 1, .1m, game.Id, 20m, out _);

        var result = marketplace.GetOpenSpotProjections(SpotSortOrder.PriceLowToHigh);

        CollectionAssert.AreEqual(new[] { "Near St", "Far St", "Expensive St" }, result.Select(spot => spot.Address).ToArray());
    }

    [TestMethod]
    public void DistanceIsLabeledFromFountainSquareOnlyForGeocodedListings()
    {
        var catalog = new SeededHomeGameCatalog();
        var marketplace = new QcSpotMarketplace(new InMemoryQcSpotStore(catalog), catalog, NullLogger<QcSpotMarketplace>.Instance);
        var game = catalog.GetGames()[0];
        Assert.IsTrue(marketplace.TryCreateListing("Host", "801 Plum St", 1, .4m, game.Id, 20m, "801 PLUM ST, CINCINNATI, OH, 45202", 39.1043, -84.5189, out _));
        Assert.IsTrue(marketplace.TryCreateListing("Host", "Legacy St", 1, .9m, game.Id, 20m, out _));

        var spots = marketplace.GetOpenSpotProjections().ToDictionary(spot => spot.Address);

        Assert.AreEqual("Fountain Square", spots["801 Plum St"].DistanceFrom);
        Assert.AreEqual(game.Stadium, spots["Legacy St"].DistanceFrom);
    }

    [TestMethod]
    public void ParameterlessProjectionRemainsClosestFirst()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var game = catalog.GetGames()[0];
        marketplace.TryCreateListing("Far", "Far St", 1, 2m, game.Id, 10m, out _);
        marketplace.TryCreateListing("Near", "Near St", 1, .2m, game.Id, 20m, out _);

        var result = marketplace.GetOpenSpotProjections();

        CollectionAssert.AreEqual(new[] { "Near St", "Far St" }, result.Select(spot => spot.Address).ToArray());
    }
}
