using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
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
    public void ListingPostIgnoresValidationErrorsFromOtherForms()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var model = new IndexModel(new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance));
        model.TempData = new TempDataDictionary(new DefaultHttpContext(), new TestTempDataProvider());
        model.Listing.HomeownerName = "Host";
        model.Listing.Address = "123 Main St";
        model.Listing.TotalSpaces = 1;
        model.Listing.WalkingDistance = .5m;
        model.Listing.GameId = catalog.GetGames()[0].Id;
        model.Listing.PricePerSpot = 20m;
        model.ModelState.AddModelError("Rating.Stars", "Invalid rating");
        model.ModelState.AddModelError("Reservation.Email", "Invalid email");

        var result = model.OnPostList();

        Assert.IsInstanceOfType(result, typeof(Microsoft.AspNetCore.Mvc.RedirectToPageResult));
    }

    [TestMethod]
    [DataRow("price-asc", "price-asc")]
    [DataRow("price-desc", "price-desc")]
    [DataRow("banana", "distance")]
    [DataRow(null, "distance")]
    public void ListingRedirectKeepsSelectedSort(string? postedSort, string expectedSort)
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var model = new IndexModel(new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance));
        model.TempData = new TempDataDictionary(new DefaultHttpContext(), new TestTempDataProvider());
        model.Sort = postedSort;
        model.Listing.HomeownerName = "Host";
        model.Listing.Address = "123 Main St";
        model.Listing.TotalSpaces = 1;
        model.Listing.WalkingDistance = .5m;
        model.Listing.GameId = catalog.GetGames()[0].Id;
        model.Listing.PricePerSpot = 20m;

        var result = model.OnPostList() as Microsoft.AspNetCore.Mvc.RedirectToPageResult;

        Assert.IsNotNull(result);
        Assert.AreEqual(expectedSort, result.RouteValues?["sort"]);
    }

    [TestMethod]
    public void InvalidListingDoesNotCreateListing()
    {
        var model = CreateModel();
        model.ModelState.AddModelError("Listing.TotalSpaces", "Required");
        model.OnPostList();
        Assert.AreEqual(0, model.OpenSpots.Count);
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
