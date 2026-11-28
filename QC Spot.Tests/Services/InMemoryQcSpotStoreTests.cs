using QC_Spot.Models;
using QC_Spot.Services;

namespace QC_Spot.Tests.Services;

[TestClass]
public sealed class InMemoryQcSpotStoreTests
{
    [TestMethod]
    public void ReservationCannotExceedCapacity()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var game = catalog.GetGames()[0];
        var listing = new ParkingSpotListing { HomeownerName = "Host", Address = "Main St", TotalSpaces = 1, HomeGameId = game.Id, PricePerSpot = 20, WalkingDistance = 1 };
        store.AddListing(listing);

        Assert.IsTrue(store.TryReserve(listing.Id, "Fan", "fan@example.com", "ABC123", out _));
        Assert.IsFalse(store.TryReserve(listing.Id, "Fan 2", "fan2@example.com", "XYZ789", out _));
    }

    [TestMethod]
    public void RatingIsAcceptedOnlyOnce()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var game = catalog.GetGames()[0];
        var listing = new ParkingSpotListing { HomeownerName = "Host", Address = "Main St", TotalSpaces = 1, HomeGameId = game.Id, PricePerSpot = 20, WalkingDistance = 1 };
        store.AddListing(listing);
        Assert.IsTrue(store.TryReserve(listing.Id, "Fan", "fan@example.com", "ABC123", out var reservation));
        game.Start = DateTimeOffset.Now.AddMinutes(-1);

        Assert.IsTrue(store.TryAddRating(reservation!.Id, 5, out _));
        Assert.IsFalse(store.TryAddRating(reservation.Id, 4, out _));
    }

    [TestMethod]
    public void CanceledReservationCannotBeRated()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var game = catalog.GetGames()[0];
        var listing = new ParkingSpotListing { HomeownerName = "Host", Address = "Main St", TotalSpaces = 1, HomeGameId = game.Id, PricePerSpot = 20, WalkingDistance = 1 };
        store.AddListing(listing);
        Assert.IsTrue(store.TryReserve(listing.Id, "Fan", "fan@example.com", "ABC123", out var reservation));
        Assert.IsTrue(store.TryCancel(reservation!.Id, reservation.Email, out _));
        game.Start = DateTimeOffset.Now.AddMinutes(-1);

        Assert.IsFalse(store.TryAddRating(reservation.Id, 5, out var error));
        Assert.AreEqual("The reservation could not be found.", error);
    }

    [TestMethod]
    public void LegacyListingWithNullLocationFieldsStillLoads()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        store.AddListing(new ParkingSpotListing { HomeownerName = "Host", Address = "Legacy St", TotalSpaces = 1, HomeGameId = catalog.GetGames()[0].Id, PricePerSpot = 20, WalkingDistance = 1 });

        var listing = store.Listings.Single();

        Assert.IsNull(listing.Latitude);
        Assert.IsNull(listing.Longitude);
        Assert.IsNull(listing.MatchedAddress);
        Assert.IsTrue(store.TryReserve(listing.Id, "Fan", "fan@example.com", "ABC123", out _));
    }

}
