using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using QC_Spot.Data;
using QC_Spot.Models;
using QC_Spot.Services;

namespace QC_Spot.Tests.Services;

// Runs the database store against an in-memory SQLite database, so the EF Core mapping,
// concurrency token, and unique rating index are exercised without needing Azure SQL.
[TestClass]
public sealed class SqlQcSpotStoreTests
{
    private SqliteConnection _connection = null!;
    private TestContextFactory _factory = null!;

    [TestInitialize]
    public void CreateDatabase()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _factory = new TestContextFactory(new DbContextOptionsBuilder<QcSpotDbContext>().UseSqlite(_connection).Options);
        using var db = _factory.CreateDbContext();
        db.Database.EnsureCreated();
    }

    [TestCleanup]
    public void DropDatabase() => _connection.Dispose();

    [TestMethod]
    public void ListingSurvivesANewStoreInstance()
    {
        var catalog = new SeededHomeGameCatalog();
        var listing = NewListing(catalog.GetGames()[0].Id, totalSpaces: 2);
        NewStore(catalog).AddListing(listing);

        // A new catalog and store simulate the app restarting.
        var restartedCatalog = new SeededHomeGameCatalog();
        var restartedStore = NewStore(restartedCatalog);

        var saved = restartedStore.Listings.Single();
        Assert.AreEqual(listing.Id, saved.Id);
        Assert.AreEqual(25.50m, saved.PricePerSpot);
        Assert.IsTrue(restartedCatalog.GetGames().Any(game => game.Id == saved.HomeGameId));
    }

    [TestMethod]
    public void LegacyListingWithNullLocationFieldsStillLoads()
    {
        var catalog = new SeededHomeGameCatalog();
        var listing = NewListing(catalog.GetGames()[0].Id, totalSpaces: 1);
        NewStore(catalog).AddListing(listing);

        var loaded = NewStore(new SeededHomeGameCatalog()).Listings.Single();

        Assert.IsNull(loaded.Latitude);
        Assert.IsNull(loaded.Longitude);
        Assert.IsNull(loaded.MatchedAddress);
    }

    [TestMethod]
    public void GeocodedListingRoundTripsThroughTheDatabase()
    {
        var catalog = new SeededHomeGameCatalog();
        var marketplace = new QcSpotMarketplace(NewStore(catalog), catalog, NullLogger<QcSpotMarketplace>.Instance);
        Assert.IsTrue(marketplace.TryCreateListing("Host", "412 Elm St", 2, 1.38m, catalog.GetGames()[0].Id, 30m,
            "412 ELM ST, CINCINNATI, OH, 45220", 39.1218, -84.5120, out var error), error);

        var loaded = NewStore(new SeededHomeGameCatalog()).Listings.Single();

        Assert.AreEqual("412 Elm St", loaded.Address);
        Assert.AreEqual("412 ELM ST, CINCINNATI, OH, 45220", loaded.MatchedAddress);
        Assert.AreEqual(39.1218, loaded.Latitude);
        Assert.AreEqual(-84.5120, loaded.Longitude);
        Assert.AreEqual(1.38m, loaded.WalkingDistance);
    }

    [TestMethod]
    public void LegacyListingStaysVisibleAndReservableThroughTheMarketplace()
    {
        var catalog = new SeededHomeGameCatalog();
        var listing = NewListing(catalog.GetGames()[0].Id, totalSpaces: 1);
        NewStore(catalog).AddListing(listing);
        var marketplace = new QcSpotMarketplace(NewStore(catalog), catalog, NullLogger<QcSpotMarketplace>.Instance);

        Assert.AreEqual(listing.Id, marketplace.GetOpenSpotProjections().Single().Id);
        Assert.IsTrue(marketplace.TryReserve(listing.Id, "Fan", "fan@example.com", "ABC123", out _, out var error), error);
        Assert.AreEqual(0, marketplace.GetOpenSpotProjections().Count);
    }

    [TestMethod]
    public void ReservationCannotExceedCapacity()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = NewStore(catalog);
        var listing = NewListing(catalog.GetGames()[0].Id, totalSpaces: 1);
        store.AddListing(listing);

        Assert.IsTrue(store.TryReserve(listing.Id, "Fan", "fan@example.com", "ABC123", out var reservation));
        Assert.IsFalse(store.TryReserve(listing.Id, "Fan 2", "fan2@example.com", "XYZ789", out _));
        Assert.AreEqual(1, store.Listings.Single().ReservedSpaces);
        Assert.AreEqual(reservation!.Id, store.Reservations.Single().Id);
    }

    [TestMethod]
    public void CancelFreesTheSpot()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = NewStore(catalog);
        var listing = NewListing(catalog.GetGames()[0].Id, totalSpaces: 1);
        store.AddListing(listing);
        Assert.IsTrue(store.TryReserve(listing.Id, "Fan", "fan@example.com", "ABC123", out var reservation));

        Assert.IsFalse(store.TryCancel(reservation!.Id, "someone@example.com", out _));
        Assert.IsTrue(store.TryCancel(reservation.Id, "FAN@example.com", out var error), error);

        Assert.IsTrue(store.Reservations.Single().IsCanceled);
        Assert.AreEqual(0, store.Listings.Single().ReservedSpaces);
        Assert.IsTrue(store.TryReserve(listing.Id, "Fan 2", "fan2@example.com", "XYZ789", out _));
    }

    [TestMethod]
    public void RatingIsAcceptedOnlyOnce()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = NewStore(catalog);
        var game = catalog.GetGames()[0];
        var listing = NewListing(game.Id, totalSpaces: 1);
        store.AddListing(listing);
        Assert.IsTrue(store.TryReserve(listing.Id, "Fan", "fan@example.com", "ABC123", out var reservation));
        game.Start = DateTimeOffset.Now.AddMinutes(-1);

        Assert.IsTrue(store.TryAddRating(reservation!.Id, 5, out _));
        Assert.IsFalse(store.TryAddRating(reservation.Id, 4, out var error));
        Assert.AreEqual("This reservation has already been rated.", error);
        Assert.AreEqual(5, store.Ratings.Single().Stars);
    }

    [TestMethod]
    public void CanceledReservationCannotBeRated()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = NewStore(catalog);
        var game = catalog.GetGames()[0];
        var listing = NewListing(game.Id, totalSpaces: 1);
        store.AddListing(listing);
        Assert.IsTrue(store.TryReserve(listing.Id, "Fan", "fan@example.com", "ABC123", out var reservation));
        Assert.IsTrue(store.TryCancel(reservation!.Id, reservation.Email, out _));
        game.Start = DateTimeOffset.Now.AddMinutes(-1);

        Assert.IsFalse(store.TryAddRating(reservation.Id, 5, out var error));
        Assert.AreEqual("The reservation could not be found.", error);
    }

    [TestMethod]
    public void MarketplaceSortsSpotsFromTheDatabaseByPrice()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = NewStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var gameId = catalog.GetGames()[0].Id;
        Assert.IsTrue(marketplace.TryCreateListing("Host", "3 Pricey St", 2, 0.5m, gameId, 30m, out _));
        Assert.IsTrue(marketplace.TryCreateListing("Host", "1 Cheap St", 2, 0.9m, gameId, 5m, out _));
        Assert.IsTrue(marketplace.TryCreateListing("Host", "2 Mid St", 2, 0.2m, gameId, 15m, out _));

        var addresses = marketplace.GetOpenSpotProjections(SpotSortOrder.PriceLowToHigh).Select(spot => spot.Address).ToList();

        CollectionAssert.AreEqual(new[] { "1 Cheap St", "2 Mid St", "3 Pricey St" }, addresses);
    }

    [TestMethod]
    public void SeededGamesKeepTheSameIdsAcrossRestarts()
    {
        var first = new SeededHomeGameCatalog().GetGames().Select(game => game.Id).ToList();
        var second = new SeededHomeGameCatalog().GetGames().Select(game => game.Id).ToList();

        CollectionAssert.AreEqual(first, second);
        Assert.AreEqual(3, first.Distinct().Count());
    }

    [TestMethod]
    public void ConcurrencyTokenRejectsAStaleReservedSpacesUpdate()
    {
        var catalog = new SeededHomeGameCatalog();
        var listing = NewListing(catalog.GetGames()[0].Id, totalSpaces: 1);
        NewStore(catalog).AddListing(listing);

        // Two requests load the same listing before either one saves.
        using var first = _factory.CreateDbContext();
        using var second = _factory.CreateDbContext();
        var firstCopy = first.Listings.Single(item => item.Id == listing.Id);
        var secondCopy = second.Listings.Single(item => item.Id == listing.Id);

        firstCopy.ReservedSpaces++;
        first.SaveChanges();
        secondCopy.ReservedSpaces++;

        Assert.ThrowsException<DbUpdateConcurrencyException>(() => second.SaveChanges());
        Assert.AreEqual(1, NewStore(catalog).Listings.Single().ReservedSpaces);
    }

    [TestMethod]
    public void RatingSaveFailureIsNotReportedAsAlreadyRated()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = NewStore(catalog);
        var game = catalog.GetGames()[0];
        var listing = NewListing(game.Id, totalSpaces: 1);
        store.AddListing(listing);
        Assert.IsTrue(store.TryReserve(listing.Id, "Fan", "fan@example.com", "ABC123", out var reservation));
        game.Start = DateTimeOffset.Now.AddMinutes(-1);

        // Make every rating insert fail with a database error that isn't a duplicate rating.
        using (var db = _factory.CreateDbContext())
        {
            db.Database.ExecuteSqlRaw("CREATE TRIGGER FailRatingInsert BEFORE INSERT ON Ratings BEGIN SELECT RAISE(ABORT, 'simulated failure'); END;");
        }

        Assert.IsFalse(store.TryAddRating(reservation!.Id, 5, out var error));
        Assert.AreEqual("Your rating couldn't be saved right now. Please try again.", error);
        Assert.AreEqual(0, store.Ratings.Count);
    }

    private SqlQcSpotStore NewStore(SeededHomeGameCatalog catalog) =>
        new(_factory, catalog, NullLogger<SqlQcSpotStore>.Instance);

    private static ParkingSpotListing NewListing(Guid gameId, int totalSpaces) => new()
    {
        HomeownerName = "Host",
        Address = "Main St",
        TotalSpaces = totalSpaces,
        HomeGameId = gameId,
        PricePerSpot = 25.50m,
        WalkingDistance = 1
    };

    private sealed class TestContextFactory(DbContextOptions<QcSpotDbContext> options) : IDbContextFactory<QcSpotDbContext>
    {
        public QcSpotDbContext CreateDbContext() => new(options);
    }
}
