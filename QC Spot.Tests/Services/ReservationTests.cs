using Microsoft.Extensions.Logging.Abstractions;
using QC_Spot.Models;
using QC_Spot.Services;

namespace QC_Spot.Tests.Services;

[TestClass]
public sealed class ReservationTests
{
    [TestMethod]
    public void ValidReservationStoresPriceSnapshotAndReducesCapacity()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var game = catalog.GetGames()[0];
        Assert.IsTrue(marketplace.TryCreateListing("Host", "123 Main St", 1, 0.5m, game.Id, 25m, out _));
        var listing = marketplace.GetOpenListings().Single();

        Assert.IsTrue(marketplace.TryReserve(listing.Id, "Fan", "fan@example.com", "ABC123", out var reservation, out var error), error);
        Assert.AreEqual(25m, reservation!.PriceAtConfirmation);
        Assert.AreEqual(0, marketplace.GetOpenListings().Count);
    }

    [TestMethod]
    public void InvalidEmailIsRejectedWithoutThrowing()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var game = catalog.GetGames()[0];
        marketplace.TryCreateListing("Host", "123 Main St", 1, 0.5m, game.Id, 25m, out _);
        var listing = marketplace.GetOpenListings().Single();

        Assert.IsFalse(marketplace.TryReserve(listing.Id, "Fan", "not-an-email", "ABC123", out _, out var error));
        StringAssert.Contains(error, "valid email");
    }
}
