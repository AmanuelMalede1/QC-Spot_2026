using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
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
        var (_, marketplace) = CreateMarketplace();
        var model = CreateParkingModel(marketplace, ReserveForm(Guid.NewGuid()));

        await model.OnPostReserveAsync();

        Assert.IsFalse(model.ModelState.IsValid);
        StringAssert.Contains(ModelErrors(model), "no longer available");
    }

    [TestMethod]
    public async Task EmptyListingIdShowsOneError()
    {
        // Review item 5: an empty id used to add both "Choose a parking spot." and "no longer available".
        var (_, marketplace) = CreateMarketplace();
        var model = CreateParkingModel(marketplace, ReserveForm(Guid.Empty));

        await model.OnPostReserveAsync();

        var modelErrors = model.ModelState[string.Empty]!.Errors.Select(error => error.ErrorMessage).ToList();
        CollectionAssert.AreEqual(new[] { "Choose a parking spot." }, modelErrors);
    }

    [TestMethod]
    public async Task SuccessfulReservationRedirectsSoARefreshCannotBookTwice()
    {
        // Review item 1: Post/Redirect/Get, keeping the fan's sort and team in the redirect.
        var (catalog, marketplace) = CreateMarketplace();
        var game = catalog.GetGames()[0];
        var listingId = CreateListing(marketplace, game.Id, spaces: 2);
        var form = ReserveForm(listingId);
        form["sort"] = ParkingModel.PriceHighToLowSort;
        form["team"] = game.Team.ToString();
        var model = CreateParkingModel(marketplace, form);
        // [BindProperty] values are bound by the page pipeline, so set them as it would.
        model.Sort = ParkingModel.PriceHighToLowSort;
        model.TeamQuery = game.Team.ToString();

        var result = await model.OnPostReserveAsync() as RedirectToPageResult;

        Assert.IsNotNull(result, ModelErrors(model));
        Assert.IsNull(result.PageName);
        Assert.AreEqual(ParkingModel.PriceHighToLowSort, result.RouteValues?["sort"]);
        Assert.AreEqual(game.Team.ToString(), result.RouteValues?["team"]);
        var reservation = marketplace.GetReservations().Single();
        Assert.AreEqual("fan@example.com", reservation.Email);
        Assert.AreEqual(reservation.Id.ToString(), model.TempData[ParkingModel.ConfirmationIdKey]);
        Assert.AreEqual("Your parking spot is reserved. Save your confirmation details for rating after the game.", model.TempData["Success"]);
        Assert.AreEqual(1, marketplace.GetProjection(listingId)!.AvailableSpaces);
    }

    [TestMethod]
    public void ConfirmationIdComesBackFromTempDataAfterTheRedirect()
    {
        var (_, marketplace) = CreateMarketplace();
        var id = Guid.NewGuid();
        var model = AttachGet(new ParkingModel(marketplace), "");
        model.TempData[ParkingModel.ConfirmationIdKey] = id.ToString();

        model.OnGet();

        Assert.AreEqual(id, model.ConfirmationId);
    }

    [TestMethod]
    public void ConfirmationIdIsReadWhenTempDataReturnsAGuid()
    {
        // Regression: the cookie TempData serializer deserializes a GUID-shaped string as a Guid, so the
        // confirmation box vanished after the redirect while the success message still showed.
        var (_, marketplace) = CreateMarketplace();
        var id = Guid.NewGuid();
        var model = AttachGet(new ParkingModel(marketplace), "");
        model.TempData[ParkingModel.ConfirmationIdKey] = id;

        model.OnGet();

        Assert.AreEqual(id, model.ConfirmationId);
    }

    [TestMethod]
    public void NoConfirmationWithoutAReservation()
    {
        var model = AttachGet(new ParkingModel(CreateMarketplace().Marketplace), "");

        model.OnGet();

        Assert.IsNull(model.ConfirmationId);
    }

    [TestMethod]
    public async Task FieldErrorsShowOnlyOnTheSubmittedCard()
    {
        // Review item 2: errors used to have nowhere to render, and the posted values filled every card.
        var (catalog, marketplace) = CreateMarketplace();
        var submitted = CreateListing(marketplace, catalog.GetGames()[0].Id);
        var other = CreateListing(marketplace, catalog.GetGames()[0].Id, address: "456 Elm St");
        var form = ReserveForm(submitted);
        form["Reservation.Email"] = "not-an-email";
        form["Reservation.FanName"] = "";
        var model = CreateParkingModel(marketplace, form);

        var result = await model.OnPostReserveAsync();

        Assert.IsInstanceOfType<PageResult>(result);
        Assert.AreEqual(submitted, model.FailedListingId);
        Assert.IsNotNull(model.FieldError(submitted, "Email"));
        Assert.IsNotNull(model.FieldError(submitted, "FanName"));
        Assert.IsNull(model.FieldError(submitted, "LicensePlate"));
        Assert.IsNull(model.FieldError(other, "Email"));
        Assert.AreEqual(0, marketplace.GetReservations().Count);
    }

    [TestMethod]
    public async Task ReserveWithFieldsLeftOutShowsValidationInsteadOfReserving()
    {
        var (catalog, marketplace) = CreateMarketplace();
        var listingId = CreateListing(marketplace, catalog.GetGames()[0].Id);
        var model = CreateParkingModel(marketplace, new Dictionary<string, StringValues> { ["Reservation.ListingId"] = listingId.ToString() });

        var result = await model.OnPostReserveAsync();

        Assert.IsInstanceOfType<PageResult>(result);
        Assert.IsNotNull(model.FieldError(listingId, "FanName"));
        Assert.AreEqual(0, marketplace.GetReservations().Count);
    }

    private static Dictionary<string, StringValues> ReserveForm(Guid listingId) => new()
    {
        ["Reservation.ListingId"] = listingId.ToString(),
        ["Reservation.FanName"] = "Fan",
        ["Reservation.Email"] = "fan@example.com",
        ["Reservation.LicensePlate"] = "ABC123"
    };

    private static Guid CreateListing(IQcSpotMarketplace marketplace, Guid gameId, int spaces = 1, string address = "123 Main St")
    {
        Assert.IsTrue(marketplace.TryCreateListing("Host", address, spaces, .5m, gameId, 20m, out var error), error);
        return marketplace.GetOpenListings().Single(listing => listing.Address == address).Id;
    }

    private static (SeededHomeGameCatalog Catalog, QcSpotMarketplace Marketplace) CreateMarketplace()
    {
        var catalog = new SeededHomeGameCatalog();
        return (catalog, new QcSpotMarketplace(new InMemoryQcSpotStore(catalog), catalog, NullLogger<QcSpotMarketplace>.Instance));
    }
}
