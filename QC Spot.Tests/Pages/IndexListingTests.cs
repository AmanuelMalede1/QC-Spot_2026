using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Primitives;
using QC_Spot.Models;
using QC_Spot.Pages;
using QC_Spot.Services;

namespace QC_Spot.Tests.Pages;

[TestClass]
public sealed class IndexListingTests
{
    [TestMethod]
    public void GetLoadsGamesAndOpenSpots()
    {
        var model = CreateModel();
        model.OnGet();
        Assert.IsTrue(model.UpcomingGames.Count > 0);
        Assert.AreEqual(0, model.OpenSpots.Count);
    }

    [TestMethod]
    public async Task ListingPostIgnoresValidationErrorsFromOtherForms()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var model = IndexCancellationTests.CreatePageModel(marketplace, new Dictionary<string, StringValues>
        {
            ["Listing.HomeownerName"] = "Host",
            ["Listing.Address"] = "123 Main St",
            ["Listing.TotalSpaces"] = "1",
            ["Listing.WalkingDistance"] = "0.5",
            ["Listing.GameId"] = catalog.GetGames()[0].Id.ToString(),
            ["Listing.PricePerSpot"] = "20",
            ["Rating.Stars"] = "Invalid",
            ["Reservation.Email"] = "Invalid",
            ["sort"] = "distance"
        });

        var result = await model.OnPostListAsync();

        Assert.IsInstanceOfType(result, typeof(Microsoft.AspNetCore.Mvc.RedirectToPageResult));
    }

    [TestMethod]
    [DataRow("price-asc", "price-asc")]
    [DataRow("price-desc", "price-desc")]
    [DataRow("banana", "distance")]
    [DataRow(null, "distance")]
    public async Task ListingRedirectKeepsSelectedSort(string? postedSort, string expectedSort)
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var values = new Dictionary<string, StringValues>
        {
            ["Listing.HomeownerName"] = "Host",
            ["Listing.Address"] = "123 Main St",
            ["Listing.TotalSpaces"] = "1",
            ["Listing.WalkingDistance"] = "0.5",
            ["Listing.GameId"] = catalog.GetGames()[0].Id.ToString(),
            ["Listing.PricePerSpot"] = "20"
        };
        if (postedSort is not null) values["sort"] = postedSort;
        var model = IndexCancellationTests.CreatePageModel(marketplace, values);
        model.Sort = postedSort;

        var result = await model.OnPostListAsync() as Microsoft.AspNetCore.Mvc.RedirectToPageResult;

        Assert.IsNotNull(result);
        Assert.AreEqual(expectedSort, result.RouteValues?["sort"]);
    }

    [TestMethod]
    public async Task InvalidListingDoesNotCreateListing()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var model = IndexCancellationTests.CreatePageModel(marketplace, new Dictionary<string, StringValues>
        {
            ["Listing.HomeownerName"] = "Host",
            ["Listing.Address"] = "123 Main St",
            ["Listing.TotalSpaces"] = "Invalid",
            ["Listing.WalkingDistance"] = "0.5",
            ["Listing.GameId"] = catalog.GetGames()[0].Id.ToString(),
            ["Listing.PricePerSpot"] = "20"
        });
        await model.OnPostListAsync();
        Assert.AreEqual(0, model.OpenSpots.Count);
    }

    [TestMethod]
    public async Task ListingHandlerBindsOnlyListingFormAndCreatesListing()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var gameId = catalog.GetGames()[0].Id;
        var model = IndexCancellationTests.CreatePageModel(marketplace, new Dictionary<string, StringValues>
        {
            ["Listing.HomeownerName"] = "Host",
            ["Listing.Address"] = "123 Main St",
            ["Listing.TotalSpaces"] = "2",
            ["Listing.WalkingDistance"] = "0.5",
            ["Listing.GameId"] = gameId.ToString(),
            ["Listing.PricePerSpot"] = "25",
            ["Reservation.ListingId"] = "not-a-guid",
            ["Reservation.Email"] = "not-an-email",
            ["Cancellation.ReservationId"] = "not-a-guid",
            ["Cancellation.Email"] = "not-an-email"
        });

        var result = await model.OnPostListAsync();

        Assert.IsInstanceOfType<RedirectToPageResult>(result);
        var listing = marketplace.GetOpenListings().Single();
        Assert.AreEqual("Host", listing.HomeownerName);
        Assert.AreEqual("123 Main St", listing.Address);
        Assert.AreEqual(2, listing.TotalSpaces);
        Assert.AreEqual(gameId, listing.HomeGameId);
        Assert.IsTrue(model.ModelState.IsValid);
    }

    [TestMethod]
    public void CancellationConfirmationIdIsBlankByDefault()
    {
        Assert.IsNull(new CancellationInput().ReservationId);
    }

    private static IndexModel CreateModel()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        return new IndexModel(new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance));
    }

    private sealed class TestTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();

        public void SaveTempData(HttpContext context, IDictionary<string, object> values)
        {
        }
    }
}
