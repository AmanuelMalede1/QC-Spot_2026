using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Primitives;
using QC_Spot.Pages;
using QC_Spot.Services;
using static QC_Spot.Tests.Pages.PageModelTestContext;

namespace QC_Spot.Tests.Pages;

[TestClass]
public sealed class ParkingReservationTests
{
    [TestMethod]
    public async Task MissingListingProducesAvailabilityError()
    {
        var catalog = new SeededHomeGameCatalog();
        var marketplace = new QcSpotMarketplace(new InMemoryQcSpotStore(catalog), catalog, NullLogger<QcSpotMarketplace>.Instance);
        var model = CreateParkingModel(marketplace, new Dictionary<string, StringValues>
        {
            ["Reservation.ListingId"] = Guid.NewGuid().ToString(),
            ["Reservation.FanName"] = "Fan",
            ["Reservation.Email"] = "fan@example.com",
            ["Reservation.LicensePlate"] = "ABC123"
        });

        await model.OnPostReserveAsync();

        Assert.IsFalse(model.ModelState.IsValid);
        StringAssert.Contains(ModelErrors(model), "no longer available");
    }

    [TestMethod]
    public async Task ReservationKeepsSelectedSortOrderAndTeamFilter()
    {
        var catalog = new SeededHomeGameCatalog();
        var marketplace = new QcSpotMarketplace(new InMemoryQcSpotStore(catalog), catalog, NullLogger<QcSpotMarketplace>.Instance);
        var game = catalog.GetGames()[0];
        marketplace.TryCreateListing("Host", "123 Main St", 1, .5m, game.Id, 20m, out _);
        var listing = marketplace.GetOpenListings().Single();
        var model = CreateParkingModel(marketplace, new Dictionary<string, StringValues>
        {
            ["Reservation.ListingId"] = listing.Id.ToString(),
            ["Reservation.FanName"] = "Fan",
            ["Reservation.Email"] = "fan@example.com",
            ["Reservation.LicensePlate"] = "ABC123",
            ["sort"] = ParkingModel.PriceHighToLowSort,
            ["team"] = game.Team.ToString()
        });
        // [BindProperty] values are bound by the page pipeline, so set them as it would.
        model.Sort = ParkingModel.PriceHighToLowSort;
        model.TeamQuery = game.Team.ToString();

        await model.OnPostReserveAsync();

        Assert.IsNotNull(model.ConfirmedReservation);
        Assert.AreEqual(SpotSortOrder.PriceHighToLow, model.SortOrder);
        Assert.AreEqual(game.Team, model.SelectedTeam);
        Assert.AreEqual("Your parking spot is reserved. Save your confirmation details for rating after the game.", model.TempData["Success"]);
    }

    [TestMethod]
    public void ConfirmationLinksToCancelAndRatePages()
    {
        var page = ReadPage("Parking.cshtml");

        StringAssert.Contains(page, "asp-page=\"/Cancel\"");
        StringAssert.Contains(page, "asp-page=\"/Rate\"");
    }
}
