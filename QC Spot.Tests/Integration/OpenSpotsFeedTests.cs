using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.AspNetCore.Mvc;
using QC_Spot.Models;
using QC_Spot.Pages;
using QC_Spot.Services;

namespace QC_Spot.Tests.Integration;

[TestClass]
public sealed class OpenSpotsFeedTests
{
    [TestMethod]
    public void FeedContainsOnlyOpenPrivacySafeProjections()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var game = catalog.GetGames()[0];
        marketplace.TryCreateListing("Private Host", "123 Main St", 2, 0.8m, game.Id, 30m, out _);
        var page = new OpenSpotsModel(marketplace);

        var result = page.OnGet() as JsonResult;
        var response = result!.Value as OpenSpotsFeedResponse;

        Assert.IsNotNull(response);
        Assert.AreEqual(1, response.Spots.Count);
        Assert.AreEqual("123 Main St", response.Spots[0].Address);
        Assert.AreEqual(2, response.Spots[0].AvailableSpaces);
        Assert.IsFalse(response.Spots[0].ToString().Contains("Private Host"));
    }

    [TestMethod]
    public void FullyReservedListingIsExcluded()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var game = catalog.GetGames()[0];
        marketplace.TryCreateListing("Host", "123 Main St", 1, 0.8m, game.Id, 30m, out _);
        var listing = marketplace.GetOpenListings().Single();
        marketplace.TryReserve(listing.Id, "Fan", "fan@example.com", "ABC123", out _, out _);

        Assert.AreEqual(0, marketplace.GetOpenSpotProjections().Count);
    }

    [TestMethod]
    public void CanceledReservationRestoresCapacityInJsonFeed()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var game = catalog.GetGames()[0];
        Assert.IsTrue(marketplace.TryCreateListing("Host", "123 Main St", 2, 0.8m, game.Id, 30m, out var listingError), listingError);
        var listing = marketplace.GetOpenListings().Single();
        Assert.IsTrue(marketplace.TryReserve(listing.Id, "Fan", "fan@example.com", "ABC123", out var reservation, out var reserveError), reserveError);
        Assert.IsTrue(marketplace.TryCancel(reservation!.Id, reservation.Email, out var cancelError), cancelError);

        var result = new OpenSpotsModel(marketplace).OnGet() as JsonResult;
        var response = result!.Value as OpenSpotsFeedResponse;

        Assert.IsNotNull(response);
        Assert.AreEqual(1, response.Spots.Count);
        Assert.AreEqual(listing.Id, response.Spots[0].Id);
        Assert.AreEqual(2, response.Spots[0].AvailableSpaces);
    }

    [TestMethod]
    public void FeedRemainsClosestFirstRegardlessOfHomePageSort()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var game = catalog.GetGames()[0];
        marketplace.TryCreateListing("Far Host", "Far St", 1, 2m, game.Id, 10m, out _);
        marketplace.TryCreateListing("Near Host", "Near St", 1, .2m, game.Id, 20m, out _);
        var homePage = new IndexModel(marketplace, new FakeAddressGeocoder()) { Sort = IndexModel.PriceLowToHighSort };
        homePage.OnGet();

        var page = new OpenSpotsModel(marketplace);
        var result = page.OnGet() as JsonResult;
        var response = result!.Value as OpenSpotsFeedResponse;

        Assert.AreEqual("Far St", homePage.OpenSpots[0].Address);
        Assert.AreEqual("Near St", response!.Spots[0].Address);
    }
}
