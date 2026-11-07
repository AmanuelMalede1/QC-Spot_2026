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

        await model.OnPostReserve();

        Assert.IsFalse(model.ModelState.IsValid);
        StringAssert.Contains(string.Join(" ", model.ModelState.Values.SelectMany(value => value.Errors).Select(error => error.ErrorMessage)), "no longer available");
    }
}
