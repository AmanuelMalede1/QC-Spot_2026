using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using QC_Spot.Models;
using QC_Spot.Pages;
using QC_Spot.Services;

namespace QC_Spot.Tests.Pages;

[TestClass]
public sealed class IndexCancellationTests
{
    [TestMethod]
    public async Task ReservationHandlerBindsOnlyReservationFormPrefix()
    {
        var (catalog, _, marketplace) = CreateMarketplace();
        var listingId = CreateListing(marketplace, catalog);
        var model = CreatePageModel(marketplace, new Dictionary<string, StringValues>
        {
            ["Reservation.ListingId"] = listingId.ToString(),
            ["Reservation.FanName"] = "Fan",
            ["Reservation.Email"] = "fan@example.com",
            ["Reservation.LicensePlate"] = "ABC123",
            ["Cancellation.ReservationId"] = "not-a-guid",
            ["Cancellation.Email"] = "not-an-email"
        });

        await model.OnPostReserveAsync();

        Assert.IsNotNull(model.ConfirmedReservation);
        Assert.AreEqual("fan@example.com", model.ConfirmedReservation.Email);
        Assert.IsTrue(model.ModelState.IsValid);
    }

    [TestMethod]
    public async Task CancellationHandlerBindsOnlyCancellationFormPrefixAndRestoresCapacity()
    {
        var (catalog, store, marketplace) = CreateMarketplace();
        var listingId = CreateListing(marketplace, catalog, 2);
        var reservationPage = CreatePageModel(marketplace, new Dictionary<string, StringValues>
        {
            ["Reservation.ListingId"] = listingId.ToString(),
            ["Reservation.FanName"] = "Fan",
            ["Reservation.Email"] = "fan@example.com",
            ["Reservation.LicensePlate"] = "ABC123",
            ["Cancellation.ReservationId"] = "not-a-guid"
        });
        await reservationPage.OnPostReserveAsync();
        var reservation = reservationPage.ConfirmedReservation;
        Assert.IsNotNull(reservation);
        var model = CreatePageModel(marketplace, new Dictionary<string, StringValues>
        {
            ["Cancellation.ReservationId"] = reservation.Id.ToString(),
            ["Cancellation.Email"] = reservation.Email,
            ["Reservation.ListingId"] = "not-a-guid",
            ["Reservation.FanName"] = new string('x', 101),
            ["Reservation.Email"] = "not-an-email"
        });

        var cancelResult = await model.OnPostCancelAsync();

        Assert.IsTrue(store.Reservations.Single().IsCanceled);
        Assert.AreEqual(2, marketplace.GetProjection(listingId)!.AvailableSpaces);
        Assert.IsTrue(model.ModelState.IsValid);
        Assert.IsTrue(model.TempData.ContainsKey("Success"));
        Assert.IsInstanceOfType<RedirectToPageResult>(cancelResult);
    }

    [TestMethod]
    public async Task CancellationHandlerShowsFriendlyErrorForWrongEmail()
    {
        var (catalog, store, marketplace) = CreateMarketplace();
        var listingId = CreateListing(marketplace, catalog, 2);
        Assert.IsTrue(marketplace.TryReserve(listingId, "Fan", "fan@example.com", "ABC123", out var reservation, out var reserveError), reserveError);
        var model = CreatePageModel(marketplace, new Dictionary<string, StringValues>
        {
            ["Cancellation.ReservationId"] = reservation!.Id.ToString(),
            ["Cancellation.Email"] = "wrong@example.com"
        });

        var result = await model.OnPostCancelAsync();

        Assert.IsInstanceOfType<PageResult>(result);
        Assert.IsFalse(store.Reservations.Single().IsCanceled);
        Assert.AreEqual(1, marketplace.GetProjection(listingId)!.AvailableSpaces);
        StringAssert.Contains(ModelErrors(model), "active reservation");
    }

    [TestMethod]
    public async Task CancellationHandlerShowsFriendlyErrorForUnknownReservation()
    {
        var (catalog, store, marketplace) = CreateMarketplace();
        var listingId = CreateListing(marketplace, catalog, 2);
        var model = CreatePageModel(marketplace, new Dictionary<string, StringValues>
        {
            ["Cancellation.ReservationId"] = Guid.NewGuid().ToString(),
            ["Cancellation.Email"] = "fan@example.com"
        });

        var result = await model.OnPostCancelAsync();

        Assert.IsInstanceOfType<PageResult>(result);
        Assert.AreEqual(0, store.Reservations.Count);
        Assert.AreEqual(2, marketplace.GetProjection(listingId)!.AvailableSpaces);
        Assert.IsFalse(string.IsNullOrWhiteSpace(ModelErrors(model)));
    }

    [TestMethod]
    public async Task CancellationHandlerShowsFriendlyErrorForAlreadyCanceledReservation()
    {
        var (catalog, store, marketplace) = CreateMarketplace();
        var listingId = CreateListing(marketplace, catalog, 2);
        Assert.IsTrue(marketplace.TryReserve(listingId, "Fan", "fan@example.com", "ABC123", out var reservation, out var reserveError), reserveError);
        Assert.IsTrue(marketplace.TryCancel(reservation!.Id, reservation.Email, out var cancelError), cancelError);
        var model = CreatePageModel(marketplace, new Dictionary<string, StringValues>
        {
            ["Cancellation.ReservationId"] = reservation.Id.ToString(),
            ["Cancellation.Email"] = reservation.Email
        });

        var result = await model.OnPostCancelAsync();

        Assert.IsInstanceOfType<PageResult>(result);
        Assert.IsTrue(store.Reservations.Single().IsCanceled);
        Assert.AreEqual(2, marketplace.GetProjection(listingId)!.AvailableSpaces);
        Assert.IsFalse(string.IsNullOrWhiteSpace(ModelErrors(model)));
    }

    [TestMethod]
    public async Task CancellationHandlerShowsFriendlyErrorAfterGameStarts()
    {
        var (catalog, store, marketplace) = CreateMarketplace();
        var listingId = CreateListing(marketplace, catalog, 2);
        Assert.IsTrue(marketplace.TryReserve(listingId, "Fan", "fan@example.com", "ABC123", out var reservation, out var reserveError), reserveError);
        catalog.GetGames()[0].Start = DateTimeOffset.Now.AddMinutes(-1);
        var model = CreatePageModel(marketplace, new Dictionary<string, StringValues>
        {
            ["Cancellation.ReservationId"] = reservation!.Id.ToString(),
            ["Cancellation.Email"] = reservation.Email
        });

        var result = await model.OnPostCancelAsync();

        Assert.IsInstanceOfType<PageResult>(result);
        Assert.IsFalse(store.Reservations.Single().IsCanceled);
        Assert.AreEqual(1, marketplace.GetProjection(listingId)!.AvailableSpaces);
        StringAssert.Contains(ModelErrors(model), "game");
    }

    [TestMethod]
    public void HomePageDisplaysConfirmationIdAndCancellationForm()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../QC Spot"));
        var page = File.ReadAllText(Path.Combine(root, "Pages", "Index.cshtml"));

        StringAssert.Contains(page, "Model.ConfirmedReservation.Id");
        StringAssert.Contains(page, "asp-page-handler=\"Cancel\"");
        StringAssert.Contains(page, "asp-for=\"Cancellation.ReservationId\"");
        StringAssert.Contains(page, "asp-for=\"Cancellation.Email\"");
    }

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

    internal static IndexModel CreatePageModel(IQcSpotMarketplace marketplace, Dictionary<string, StringValues> values, IAddressGeocoder? geocoder = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMvcCore();
        var serviceProvider = services.BuildServiceProvider();
        var httpContext = new DefaultHttpContext { RequestServices = serviceProvider };
        httpContext.Request.Method = "POST";
        httpContext.Request.ContentType = "application/x-www-form-urlencoded";
        httpContext.Request.Form = new FormCollection(values);
        var actionContext = new ActionContext(httpContext, new RouteData(), new PageActionDescriptor(), new ModelStateDictionary());
        var pageContext = new PageContext(actionContext)
        {
            ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), actionContext.ModelState),
            ValueProviderFactories = serviceProvider.GetRequiredService<IOptions<MvcOptions>>().Value.ValueProviderFactories
        };
        var model = new IndexModel(marketplace, geocoder ?? new FakeAddressGeocoder())
        {
            PageContext = pageContext,
            TempData = new TempDataDictionary(httpContext, new EmptyTempDataProvider())
        };
        return model;
    }

    private static string ModelErrors(IndexModel model) =>
        string.Join(" ", model.ModelState.Values.SelectMany(value => value.Errors).Select(error => error.ErrorMessage));

    private sealed class EmptyTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();

        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }
}
