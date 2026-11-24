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

    [TestMethod]
    public void SuccessfulCancellationRestoresSpaceCount()
    {
        var (catalog, store, marketplace, listing, reservation) = CreateReservation(2);

        Assert.IsTrue(marketplace.TryCancel(reservation.Id, reservation.Email, out var error), error);

        Assert.IsTrue(store.Reservations.Single().IsCanceled);
        Assert.AreEqual(2, marketplace.GetProjection(listing.Id)!.AvailableSpaces);
    }

    [TestMethod]
    public void CancellationWithWrongEmailIsRejectedWithoutChangingCapacity()
    {
        var (_, store, marketplace, listing, reservation) = CreateReservation(2);

        Assert.IsFalse(marketplace.TryCancel(reservation.Id, "other@example.com", out var error));

        Assert.IsFalse(store.Reservations.Single().IsCanceled);
        Assert.AreEqual(1, marketplace.GetProjection(listing.Id)!.AvailableSpaces);
        StringAssert.Contains(error, "active reservation");
    }

    [TestMethod]
    public void UnknownReservationIdIsRejectedWithoutChangingCapacity()
    {
        var (_, store, marketplace, listing, reservation) = CreateReservation(2);

        Assert.IsFalse(marketplace.TryCancel(Guid.NewGuid(), reservation.Email, out var error));

        Assert.IsFalse(store.Reservations.Single().IsCanceled);
        Assert.AreEqual(1, marketplace.GetProjection(listing.Id)!.AvailableSpaces);
        Assert.IsFalse(string.IsNullOrWhiteSpace(error));
    }

    [TestMethod]
    public void AlreadyCanceledReservationIsRejectedWithoutRestoringCapacityAgain()
    {
        var (_, store, marketplace, listing, reservation) = CreateReservation(2);
        Assert.IsTrue(marketplace.TryCancel(reservation.Id, reservation.Email, out _));

        Assert.IsFalse(marketplace.TryCancel(reservation.Id, reservation.Email, out var error));

        Assert.IsTrue(store.Reservations.Single().IsCanceled);
        Assert.AreEqual(2, marketplace.GetProjection(listing.Id)!.AvailableSpaces);
        Assert.IsFalse(string.IsNullOrWhiteSpace(error));
    }

    [TestMethod]
    public void CancellationAfterGameStartIsRejectedWithoutChangingCapacity()
    {
        var (catalog, store, marketplace, listing, reservation) = CreateReservation(2);
        catalog.GetGames()[0].Start = DateTimeOffset.Now.AddMinutes(-1);

        Assert.IsFalse(marketplace.TryCancel(reservation.Id, reservation.Email, out var error));

        Assert.IsFalse(store.Reservations.Single().IsCanceled);
        Assert.AreEqual(1, marketplace.GetProjection(listing.Id)!.AvailableSpaces);
        StringAssert.Contains(error, "game");
    }

    private static (SeededHomeGameCatalog Catalog, InMemoryQcSpotStore Store, QcSpotMarketplace Marketplace, ParkingSpotListing Listing, Reservation Reservation) CreateReservation(int spaces)
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var game = catalog.GetGames()[0];
        Assert.IsTrue(marketplace.TryCreateListing("Host", "123 Main St", spaces, 0.5m, game.Id, 25m, out _));
        var listing = marketplace.GetOpenListings().Single();
        Assert.IsTrue(marketplace.TryReserve(listing.Id, "Fan", "fan@example.com", "ABC123", out var reservation, out var error), error);
        return (catalog, store, marketplace, listing, reservation!);
    }
}
