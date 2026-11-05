using Microsoft.Extensions.Logging.Abstractions;
using QC_Spot.Models;
using QC_Spot.Services;

namespace QC_Spot.Tests.Services;

[TestClass]
public sealed class RatingTests
{
    [TestMethod]
    public void MarketplaceProjectionShowsAverageRating()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var game = catalog.GetGames()[0];
        marketplace.TryCreateListing("Host", "123 Main St", 2, 0.5m, game.Id, 25m, out _);
        var listing = marketplace.GetOpenListings().Single();
        Assert.IsTrue(marketplace.TryReserve(listing.Id, "Fan", "fan@example.com", "ABC123", out var reservation, out _));
        game.Start = DateTimeOffset.Now.AddMinutes(-1);

        Assert.IsTrue(marketplace.TryRate(reservation!.Id, 5, out _));
        var projection = marketplace.GetProjection(listing.Id);

        Assert.IsNotNull(projection);
        Assert.AreEqual(5d, projection.AverageRating);
        Assert.AreEqual(1, projection.RatingCount);
    }
}
