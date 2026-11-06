using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging.Abstractions;
using QC_Spot.Pages;
using QC_Spot.Services;

namespace QC_Spot.Tests.Pages;

[TestClass]
public sealed class IndexReservationTests
{
    [TestMethod]
    public void MissingListingProducesAvailabilityError()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var model = new IndexModel(new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance));
        model.Reservation.ListingId = Guid.NewGuid();

        model.OnPostReserve();

        Assert.IsFalse(model.ModelState.IsValid);
        StringAssert.Contains(string.Join(" ", model.ModelState.Values.SelectMany(value => value.Errors).Select(error => error.ErrorMessage)), "no longer available");
    }

    [TestMethod]
    public void ReservationKeepsSelectedSortOrder()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var game = catalog.GetGames()[0];
        marketplace.TryCreateListing("Host", "123 Main St", 1, .5m, game.Id, 20m, out _);
        var listing = marketplace.GetOpenListings().Single();
        var model = new IndexModel(marketplace)
        {
            Sort = IndexModel.PriceHighToLowSort
        };
        model.TempData = new TempDataDictionary(new DefaultHttpContext(), new TestTempDataProvider());
        model.Reservation.ListingId = listing.Id;
        model.Reservation.FanName = "Fan";
        model.Reservation.Email = "fan@example.com";
        model.Reservation.LicensePlate = "ABC123";

        model.OnPostReserve();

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
