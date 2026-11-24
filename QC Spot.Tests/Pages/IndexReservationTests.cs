using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Primitives;
using QC_Spot.Pages;
using QC_Spot.Services;

namespace QC_Spot.Tests.Pages;

[TestClass]
public sealed class IndexReservationTests
{
    [TestMethod]
    public async Task MissingListingProducesAvailabilityError()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var model = IndexCancellationTests.CreatePageModel(marketplace, new Dictionary<string, StringValues>
        {
            ["Reservation.ListingId"] = Guid.NewGuid().ToString(),
            ["Reservation.FanName"] = "Fan",
            ["Reservation.Email"] = "fan@example.com",
            ["Reservation.LicensePlate"] = "ABC123"
        });

        await model.OnPostReserveAsync();

        Assert.IsFalse(model.ModelState.IsValid);
        StringAssert.Contains(string.Join(" ", model.ModelState.Values.SelectMany(value => value.Errors).Select(error => error.ErrorMessage)), "no longer available");
    }

    [TestMethod]
    public async Task ReservationKeepsSelectedSortOrder()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var game = catalog.GetGames()[0];
        marketplace.TryCreateListing("Host", "123 Main St", 1, .5m, game.Id, 20m, out _);
        var listing = marketplace.GetOpenListings().Single();
        var model = IndexCancellationTests.CreatePageModel(marketplace, new Dictionary<string, StringValues>
        {
            ["Reservation.ListingId"] = listing.Id.ToString(),
            ["Reservation.FanName"] = "Fan",
            ["Reservation.Email"] = "fan@example.com",
            ["Reservation.LicensePlate"] = "ABC123",
            ["sort"] = IndexModel.PriceHighToLowSort
        });
        model.Sort = IndexModel.PriceHighToLowSort;

        await model.OnPostReserveAsync();

        Assert.AreEqual(SpotSortOrder.PriceHighToLow, model.SortOrder);
    }

    private sealed class TestTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();

        public void SaveTempData(HttpContext context, IDictionary<string, object> values)
        {
        }
    }
}
