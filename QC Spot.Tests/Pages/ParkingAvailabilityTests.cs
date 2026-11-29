using Microsoft.Extensions.Logging.Abstractions;
using QC_Spot.Pages;
using QC_Spot.Services;

namespace QC_Spot.Tests.Pages;

[TestClass]
public sealed class ParkingAvailabilityTests
{
    [TestMethod]
    public void ParkingPageUsesDistanceOrderedOpenSpotsAndHomeCountsThem()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var game = catalog.GetGames()[0];
        marketplace.TryCreateListing("Far", "Far St", 1, 2m, game.Id, 20m, out _);
        marketplace.TryCreateListing("Near", "Near St", 1, .2m, game.Id, 20m, out _);
        var parking = new ParkingModel(marketplace);
        var home = new IndexModel(marketplace, new FakeAddressGeocoder());

        parking.OnGet();
        home.OnGet();

        Assert.AreEqual("Near St", parking.OpenSpots[0].Address);
        Assert.AreEqual(2, home.OpenCount(game.Id));
    }

    [TestMethod]
    public void ParkingPageSortsPriceLowToHighWithDistanceTieBreaker()
    {
        var model = CreateModel();
        model.Sort = ParkingModel.PriceLowToHighSort;
        model.OnGet();

        CollectionAssert.AreEqual(new[] { "Cheap Near St", "Cheap Far St", "Expensive St" }, model.OpenSpots.Select(spot => spot.Address).ToArray());
    }

    [TestMethod]
    public void ParkingPageSortsPriceHighToLowWithDistanceTieBreaker()
    {
        var model = CreateModel();
        model.Sort = ParkingModel.PriceHighToLowSort;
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

        foreach (var sort in new string?[] { ParkingModel.ClosestSort, ParkingModel.PriceLowToHighSort, ParkingModel.PriceHighToLowSort, null, "unknown" })
        {
            var model = new ParkingModel(marketplace) { Sort = sort };
            model.OnGet();

            CollectionAssert.AreEqual(new[] { "Open St" }, model.OpenSpots.Select(spot => spot.Address).ToArray());
        }

        var emptyStore = new InMemoryQcSpotStore(catalog);
        var emptyModel = new ParkingModel(new QcSpotMarketplace(emptyStore, catalog, NullLogger<QcSpotMarketplace>.Instance));
        foreach (var sort in new string?[] { ParkingModel.ClosestSort, ParkingModel.PriceLowToHighSort, ParkingModel.PriceHighToLowSort, null, "unknown" })
        {
            emptyModel.Sort = sort;
            emptyModel.OnGet();

            Assert.AreEqual(0, emptyModel.OpenSpots.Count);
        }
    }

    [TestMethod]
    public void ParkingPageNormalizesValidSortToServiceSortOrder()
    {
        var model = CreateModel();
        model.Sort = ParkingModel.PriceHighToLowSort;

        model.OnGet();

        Assert.AreEqual(SpotSortOrder.PriceHighToLow, model.SortOrder);
    }

    [TestMethod]
    public void ParkingPageFallsBackToClosestForUnknownSort()
    {
        var model = CreateModel();
        model.Sort = "not-a-sort";
        model.OnGet();

        Assert.AreEqual(ParkingModel.ClosestSort, model.Sort);
        CollectionAssert.AreEqual(new[] { "Expensive St", "Cheap Near St", "Cheap Far St" }, model.OpenSpots.Select(spot => spot.Address).ToArray());
    }

    private static ParkingModel CreateModel()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var game = catalog.GetGames()[0];
        marketplace.TryCreateListing("Cheap far", "Cheap Far St", 1, 2m, game.Id, 10m, out _);
        marketplace.TryCreateListing("Cheap near", "Cheap Near St", 1, .2m, game.Id, 10m, out _);
        marketplace.TryCreateListing("Expensive", "Expensive St", 1, .1m, game.Id, 20m, out _);
        return new ParkingModel(marketplace);
    }
}
