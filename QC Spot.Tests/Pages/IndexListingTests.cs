using Microsoft.Extensions.Logging.Abstractions;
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
}
