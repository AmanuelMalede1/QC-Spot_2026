using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Primitives;
using QC_Spot.Models;
using QC_Spot.Services;

namespace QC_Spot.Tests.Pages;

[TestClass]
public sealed class IndexListingGeocodingAcceptanceTests
{
    [TestMethod]
    public async Task ReadmeExample51SavesListingWithResolvedLocation()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var model = IndexCancellationTests.CreatePageModel(marketplace, new Dictionary<string, StringValues>
        {
            ["Listing.HomeownerName"] = "Host", ["Listing.Address"] = "412 Elm St, Cincinnati, OH 45220",
            ["Listing.TotalSpaces"] = "2", ["Listing.GameId"] = catalog.GetGames()[0].Id.ToString(), ["Listing.PricePerSpot"] = "30"
        }, new FakeAddressGeocoder(_ => GeocodeResult.Found("412 ELM ST, CINCINNATI, OH 45220", 39.1018, -84.5120)));

        var result = await model.OnPostListAsync();

        Assert.IsInstanceOfType<RedirectToPageResult>(result);
        Assert.AreEqual("412 Elm St, Cincinnati, OH 45220", store.Listings.Single().Address);
        Assert.AreEqual("412 ELM ST, CINCINNATI, OH 45220", store.Listings.Single().MatchedAddress);
    }

    [TestMethod]
    public async Task ReadmeExample52RejectsNoMatchWithoutSaving()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var model = IndexCancellationTests.CreatePageModel(marketplace, new Dictionary<string, StringValues>
        {
            ["Listing.HomeownerName"] = "Host", ["Listing.Address"] = "123 Nowhere Rd",
            ["Listing.TotalSpaces"] = "2", ["Listing.GameId"] = catalog.GetGames()[0].Id.ToString(), ["Listing.PricePerSpot"] = "30"
        }, new FakeAddressGeocoder(_ => GeocodeResult.NotFound()));

        await model.OnPostListAsync();

        StringAssert.Contains(string.Join(" ", model.ModelState.Values.SelectMany(value => value.Errors).Select(error => error.ErrorMessage)), "We couldn't find that address");
        Assert.AreEqual(0, store.Listings.Count);
    }
}
