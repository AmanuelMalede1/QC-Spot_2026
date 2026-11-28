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
        var model = new IndexModel(marketplace, new FakeAddressGeocoder());

        model.OnGet();

        Assert.AreEqual("Near St", model.OpenSpots[0].Address);
        Assert.AreEqual(2, model.OpenCount(game.Id));
    }

    [TestMethod]
    public void HomePageSortsPriceLowToHighWithDistanceTieBreaker()
    {
        var model = CreateModel();
        model.Sort = IndexModel.PriceLowToHighSort;
        model.OnGet();

        CollectionAssert.AreEqual(new[] { "Cheap Near St", "Cheap Far St", "Expensive St" }, model.OpenSpots.Select(spot => spot.Address).ToArray());
    }

    [TestMethod]
    public void HomePageSortsPriceHighToLowWithDistanceTieBreaker()
    {
        var model = CreateModel();
        model.Sort = IndexModel.PriceHighToLowSort;
        model.OnGet();

        CollectionAssert.AreEqual(new[] { "Expensive St", "Cheap Near St", "Cheap Far St" }, model.OpenSpots.Select(spot => spot.Address).ToArray());
    }

    [TestMethod]
    public void UnavailableSpotsAndEmptyStateAreUnchangedForEverySort()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var game = catalog.GetGames()[0];
        marketplace.TryCreateListing("Open", "Open St", 1, .2m, game.Id, 10m, out _);
        marketplace.TryCreateListing("Reserved", "Reserved St", 1, .1m, game.Id, 5m, out _);
        var reserved = marketplace.GetOpenListings().Single(listing => listing.Address == "Reserved St");
        marketplace.TryReserve(reserved.Id, "Fan", "fan@example.com", "ABC123", out _, out _);

        foreach (var sort in new string?[] { IndexModel.ClosestSort, IndexModel.PriceLowToHighSort, IndexModel.PriceHighToLowSort, null, "unknown" })
        {
            var model = new IndexModel(marketplace, new FakeAddressGeocoder()) { Sort = sort };
            model.OnGet();

            CollectionAssert.AreEqual(new[] { "Open St" }, model.OpenSpots.Select(spot => spot.Address).ToArray());
        }

        var emptyStore = new InMemoryQcSpotStore(catalog);
        var emptyModel = new IndexModel(new QcSpotMarketplace(emptyStore, catalog, NullLogger<QcSpotMarketplace>.Instance), new FakeAddressGeocoder());
        foreach (var sort in new string?[] { IndexModel.ClosestSort, IndexModel.PriceLowToHighSort, IndexModel.PriceHighToLowSort, null, "unknown" })
        {
            emptyModel.Sort = sort;
            emptyModel.OnGet();

            Assert.AreEqual(0, emptyModel.OpenSpots.Count);
        }
    }

    [TestMethod]
    public void HomePageNormalizesValidSortToServiceSortOrder()
    {
        var model = CreateModel();
        model.Sort = IndexModel.PriceHighToLowSort;

        model.OnGet();

        Assert.AreEqual(SpotSortOrder.PriceHighToLow, model.SortOrder);
    }

    [TestMethod]
    public void HomePageFallsBackToClosestForUnknownSort()
    {
        var model = CreateModel();
        model.Sort = "not-a-sort";
        model.OnGet();

        Assert.AreEqual(IndexModel.ClosestSort, model.Sort);
        CollectionAssert.AreEqual(new[] { "Expensive St", "Cheap Near St", "Cheap Far St" }, model.OpenSpots.Select(spot => spot.Address).ToArray());
    }

    private static IndexModel CreateModel()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var game = catalog.GetGames()[0];
        marketplace.TryCreateListing("Cheap far", "Cheap Far St", 1, 2m, game.Id, 10m, out _);
        marketplace.TryCreateListing("Cheap near", "Cheap Near St", 1, .2m, game.Id, 10m, out _);
        marketplace.TryCreateListing("Expensive", "Expensive St", 1, .1m, game.Id, 20m, out _);
        return new IndexModel(marketplace, new FakeAddressGeocoder());
    }
}
