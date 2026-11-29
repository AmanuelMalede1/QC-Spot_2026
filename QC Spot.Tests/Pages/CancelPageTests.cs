using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Primitives;
using QC_Spot.Pages;
using QC_Spot.Services;
using static QC_Spot.Tests.Pages.PageModelTestContext;

namespace QC_Spot.Tests.Pages;

[TestClass]
public sealed class CancelPageTests
{
    [TestMethod]
    public async Task ReservationHandlerBindsOnlyReservationFormPrefix()
    {
        var (catalog, _, marketplace) = CreateMarketplace();
        var listingId = CreateListing(marketplace, catalog);
        var model = CreateParkingModel(marketplace, new Dictionary<string, StringValues>
        {
            ["Reservation.ListingId"] = listingId.ToString(),
            ["Reservation.FanName"] = "Fan",
            ["Reservation.Email"] = "fan@example.com",
            ["Reservation.LicensePlate"] = "ABC123",
            ["Cancellation.ReservationId"] = "not-a-guid",
            ["Cancellation.Email"] = "not-an-email"
        });

        var result = await model.OnPostReserveAsync();

        Assert.IsInstanceOfType<RedirectToPageResult>(result, ModelErrors(model));
        Assert.AreEqual("fan@example.com", marketplace.GetReservations().Single().Email);
        Assert.IsTrue(model.ModelState.IsValid);
    }

    [TestMethod]
    public void CancelPageFillsInTheConfirmationIdFromTheLink()
    {
        // Review item 4: the confirmation on Find parking links here with ?id=.
        var id = Guid.NewGuid();
        var model = AttachGet(new CancelModel(CreateMarketplace().Marketplace), $"?id={id}");

        model.OnGet(id);

        Assert.AreEqual(id, model.Cancellation.ReservationId);
        Assert.IsTrue(model.ModelState.IsValid);
    }

    [TestMethod]
    public void CancelPageStartsBlankWithoutAnId()
    {
        var model = AttachGet(new CancelModel(CreateMarketplace().Marketplace), "");

        model.OnGet(null);

        Assert.IsNull(model.Cancellation.ReservationId);
    }

    [TestMethod]
    public async Task CancellationBindsOnlyCancellationFormRestoresCapacityAndRedirectsToCancelPage()
    {
        var (catalog, store, marketplace) = CreateMarketplace();
        var listingId = CreateListing(marketplace, catalog, 2);
        var reservationPage = CreateParkingModel(marketplace, new Dictionary<string, StringValues>
        {
            ["Reservation.ListingId"] = listingId.ToString(),
            ["Reservation.FanName"] = "Fan",
            ["Reservation.Email"] = "fan@example.com",
            ["Reservation.LicensePlate"] = "ABC123",
            ["Cancellation.ReservationId"] = "not-a-guid"
        });
        await reservationPage.OnPostReserveAsync();
        var reservation = marketplace.GetReservations().SingleOrDefault();
        Assert.IsNotNull(reservation);
        var model = CreateCancelModel(marketplace, new Dictionary<string, StringValues>
        {
            ["Cancellation.ReservationId"] = reservation.Id.ToString(),
            ["Cancellation.Email"] = reservation.Email,
            ["Reservation.ListingId"] = "not-a-guid",
            ["Reservation.FanName"] = new string('x', 101),
            ["Reservation.Email"] = "not-an-email"
        });

        var cancelResult = await model.OnPostAsync() as RedirectToPageResult;

        Assert.IsTrue(store.Reservations.Single().IsCanceled);
        Assert.AreEqual(2, marketplace.GetProjection(listingId)!.AvailableSpaces);
        Assert.IsTrue(model.ModelState.IsValid);
        Assert.AreEqual("Your parking reservation has been canceled.", model.TempData["Success"]);
        // FR-008: Post/Redirect/Get back to the Cancel page itself.
        Assert.IsNotNull(cancelResult);
        Assert.IsNull(cancelResult.PageName);
    }

    [TestMethod]
    public async Task CancellationShowsFriendlyErrorForWrongEmail()
    {
        var (catalog, store, marketplace) = CreateMarketplace();
        var listingId = CreateListing(marketplace, catalog, 2);
        Assert.IsTrue(marketplace.TryReserve(listingId, "Fan", "fan@example.com", "ABC123", out var reservation, out var reserveError), reserveError);
        var model = CreateCancelModel(marketplace, CancelForm(reservation!.Id, "wrong@example.com"));

        var result = await model.OnPostAsync();

        Assert.IsInstanceOfType<PageResult>(result);
        Assert.IsFalse(store.Reservations.Single().IsCanceled);
        Assert.AreEqual(1, marketplace.GetProjection(listingId)!.AvailableSpaces);
        StringAssert.Contains(ModelErrors(model), "active reservation");
    }

    [TestMethod]
    public async Task CancellationShowsFriendlyErrorForUnknownReservation()
    {
        var (catalog, store, marketplace) = CreateMarketplace();
        var listingId = CreateListing(marketplace, catalog, 2);
        var model = CreateCancelModel(marketplace, CancelForm(Guid.NewGuid(), "fan@example.com"));

        var result = await model.OnPostAsync();

        Assert.IsInstanceOfType<PageResult>(result);
        Assert.AreEqual(0, store.Reservations.Count);
        Assert.AreEqual(2, marketplace.GetProjection(listingId)!.AvailableSpaces);
        Assert.IsFalse(string.IsNullOrWhiteSpace(ModelErrors(model)));
    }

    [TestMethod]
    public async Task CancellationShowsFriendlyErrorForAlreadyCanceledReservation()
    {
        var (catalog, store, marketplace) = CreateMarketplace();
        var listingId = CreateListing(marketplace, catalog, 2);
        Assert.IsTrue(marketplace.TryReserve(listingId, "Fan", "fan@example.com", "ABC123", out var reservation, out var reserveError), reserveError);
        Assert.IsTrue(marketplace.TryCancel(reservation!.Id, reservation.Email, out var cancelError), cancelError);
        var model = CreateCancelModel(marketplace, CancelForm(reservation.Id, reservation.Email));

        var result = await model.OnPostAsync();

        Assert.IsInstanceOfType<PageResult>(result);
        Assert.IsTrue(store.Reservations.Single().IsCanceled);
        Assert.AreEqual(2, marketplace.GetProjection(listingId)!.AvailableSpaces);
        Assert.IsFalse(string.IsNullOrWhiteSpace(ModelErrors(model)));
    }

    [TestMethod]
    public async Task CancellationShowsFriendlyErrorAfterGameStarts()
    {
        var (catalog, store, marketplace) = CreateMarketplace();
        var listingId = CreateListing(marketplace, catalog, 2);
        Assert.IsTrue(marketplace.TryReserve(listingId, "Fan", "fan@example.com", "ABC123", out var reservation, out var reserveError), reserveError);
        catalog.GetGames()[0].Start = DateTimeOffset.Now.AddMinutes(-1);
        var model = CreateCancelModel(marketplace, CancelForm(reservation!.Id, reservation.Email));

        var result = await model.OnPostAsync();

        Assert.IsInstanceOfType<PageResult>(result);
        Assert.IsFalse(store.Reservations.Single().IsCanceled);
        Assert.AreEqual(1, marketplace.GetProjection(listingId)!.AvailableSpaces);
        StringAssert.Contains(ModelErrors(model), "game");
    }

    [TestMethod]
    public async Task CancellationWithMissingFieldsShowsValidationErrors()
    {
        var (_, _, marketplace) = CreateMarketplace();
        var model = CreateCancelModel(marketplace, new Dictionary<string, StringValues>());

        var result = await model.OnPostAsync();

        Assert.IsInstanceOfType<PageResult>(result);
        Assert.IsFalse(model.ModelState.IsValid);
    }

    [TestMethod]
    public void ParkingShowsConfirmationIdAndCancelPageShowsOnlyTheCancellationForm()
    {
        var parking = ReadPage("Parking.cshtml");
        var cancel = ReadPage("Cancel.cshtml");

        StringAssert.Contains(parking, "Model.ConfirmationId");
        StringAssert.Contains(parking, "asp-page=\"/Cancel\" asp-route-id=\"@confirmationId\"");
        StringAssert.Contains(parking, "asp-page=\"/Rate\" asp-route-id=\"@confirmationId\"");
        StringAssert.Contains(cancel, "asp-for=\"Cancellation.ReservationId\"");
        StringAssert.Contains(cancel, "asp-for=\"Cancellation.Email\"");
        Assert.AreEqual(1, cancel.Split("<form").Length - 1, "The Cancel page has exactly one form.");
        Assert.IsFalse(cancel.Contains("Rating.", StringComparison.Ordinal));
        Assert.IsFalse(cancel.Contains("Listing.", StringComparison.Ordinal));
    }

    private static Dictionary<string, StringValues> CancelForm(Guid reservationId, string email) => new()
    {
        ["Cancellation.ReservationId"] = reservationId.ToString(),
        ["Cancellation.Email"] = email
    };

    private static (SeededHomeGameCatalog Catalog, InMemoryQcSpotStore Store, QcSpotMarketplace Marketplace) CreateMarketplace()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        return (catalog, store, new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance));
    }

    private static Guid CreateListing(IQcSpotMarketplace marketplace, SeededHomeGameCatalog catalog, int spaces = 1)
    {
        Assert.IsTrue(marketplace.TryCreateListing("Host", "123 Main St", spaces, 0.5m, catalog.GetGames()[0].Id, 25m, out var error), error);
        return marketplace.GetOpenListings().Single().Id;
    }
}
