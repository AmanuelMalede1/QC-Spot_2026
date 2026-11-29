using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Primitives;
using QC_Spot.Models;
using QC_Spot.Pages;
using QC_Spot.Services;

namespace QC_Spot.Tests.Pages;

[TestClass]
public sealed class IndexListingTests
{
    [TestMethod]
    public void GetLoadsGamesAndReturnsTheHomePage()
    {
        var model = CreateModel();
        var result = model.OnGet();
        Assert.IsInstanceOfType<Microsoft.AspNetCore.Mvc.RazorPages.PageResult>(result);
        Assert.IsTrue(model.UpcomingGames.Count > 0);
    }

    [TestMethod]
    [DataRow("?team=Reds&sort=price-asc", "price-asc", "Reds")]
    [DataRow("?team=Lakers", null, "Lakers")]
    [DataRow("?sort=banana", "banana", null)]
    public void OldHomePageFilterLinksRedirectToFindParkingWithTheSameValues(string query, string? expectedSort, string? expectedTeam)
    {
        var model = PageModelTestContext.AttachGet(CreateModel(), query);

        var result = model.OnGet() as RedirectToPageResult;

        // FR-009: values are passed through untouched; the Parking page applies its own fallbacks.
        Assert.IsNotNull(result);
        Assert.AreEqual("/Parking", result.PageName);
        Assert.AreEqual(expectedSort, result.RouteValues?["sort"]);
        Assert.AreEqual(expectedTeam, result.RouteValues?["team"]);
    }

    [TestMethod]
    public void HomePageWithoutFilterQueryDoesNotRedirect()
    {
        var model = PageModelTestContext.AttachGet(CreateModel(), "?utm=newsletter");

        Assert.IsInstanceOfType<Microsoft.AspNetCore.Mvc.RazorPages.PageResult>(model.OnGet());
    }

    [TestMethod]
    public async Task ListingPostIgnoresValidationErrorsFromOtherForms()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var model = PageModelTestContext.CreateIndexModel(marketplace, new Dictionary<string, StringValues>
        {
            ["Listing.HomeownerName"] = "Host",
            ["Listing.Address"] = "123 Main St",
            ["Listing.TotalSpaces"] = "1",
            ["Listing.GameId"] = catalog.GetGames()[0].Id.ToString(),
            ["Listing.PricePerSpot"] = "20",
            ["Rating.Stars"] = "Invalid",
            ["Reservation.Email"] = "Invalid",
            ["sort"] = "distance"
        });

        var result = await model.OnPostListAsync();

        Assert.IsInstanceOfType(result, typeof(Microsoft.AspNetCore.Mvc.RedirectToPageResult));
    }

    [TestMethod]
    public async Task SuccessfulListingRedirectsToFindParking()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var model = PageModelTestContext.CreateIndexModel(marketplace, ListingForm(catalog, "123 Main St"));

        var result = await model.OnPostListAsync() as RedirectToPageResult;

        // FR-007: the homeowner lands where the new spot is listed.
        Assert.IsNotNull(result);
        Assert.AreEqual("/Parking", result.PageName);
    }

    [TestMethod]
    public async Task InvalidListingDoesNotCreateListing()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var model = PageModelTestContext.CreateIndexModel(marketplace, new Dictionary<string, StringValues>
        {
            ["Listing.HomeownerName"] = "Host",
            ["Listing.Address"] = "123 Main St",
            ["Listing.TotalSpaces"] = "Invalid",
            ["Listing.GameId"] = catalog.GetGames()[0].Id.ToString(),
            ["Listing.PricePerSpot"] = "20"
        });
        await model.OnPostListAsync();
        Assert.AreEqual(0, marketplace.GetOpenListings().Count);
    }

    [TestMethod]
    public async Task ListingHandlerBindsOnlyListingFormAndCreatesListing()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var gameId = catalog.GetGames()[0].Id;
        var model = PageModelTestContext.CreateIndexModel(marketplace, new Dictionary<string, StringValues>
        {
            ["Listing.HomeownerName"] = "Host",
            ["Listing.Address"] = "123 Main St",
            ["Listing.TotalSpaces"] = "2",
            ["Listing.GameId"] = gameId.ToString(),
            ["Listing.PricePerSpot"] = "25",
            ["Reservation.ListingId"] = "not-a-guid",
            ["Reservation.Email"] = "not-an-email",
            ["Cancellation.ReservationId"] = "not-a-guid",
            ["Cancellation.Email"] = "not-an-email"
        });

        var result = await model.OnPostListAsync();

        Assert.IsInstanceOfType<RedirectToPageResult>(result);
        var listing = marketplace.GetOpenListings().Single();
        Assert.AreEqual("Host", listing.HomeownerName);
        Assert.AreEqual("123 Main St", listing.Address);
        Assert.AreEqual(2, listing.TotalSpaces);
        Assert.AreEqual(gameId, listing.HomeGameId);
        Assert.IsTrue(model.ModelState.IsValid);
    }

    [TestMethod]
    public async Task ListingSuccessPersistsResolvedLocationAndIncludesMatchedAddress()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var model = PageModelTestContext.CreateIndexModel(marketplace, new Dictionary<string, StringValues>
        {
            ["Listing.HomeownerName"] = "Host",
            ["Listing.Address"] = "412 Elm St, Cincinnati, OH 45220",
            ["Listing.TotalSpaces"] = "2",
            ["Listing.GameId"] = catalog.GetGames()[0].Id.ToString(),
            ["Listing.PricePerSpot"] = "30"
        });

        var result = await model.OnPostListAsync();
        var listing = store.Listings.Single();

        Assert.IsInstanceOfType<RedirectToPageResult>(result);
        Assert.AreEqual("412 Elm St, Cincinnati, OH 45220", listing.Address);
        Assert.AreEqual("123 MAIN ST, CINCINNATI, OH 45220", listing.MatchedAddress);
        Assert.AreEqual(39.1018, listing.Latitude);
        Assert.AreEqual(-84.5120, listing.Longitude);
        StringAssert.Contains(model.TempData["Success"]?.ToString(), listing.MatchedAddress);
    }

    [TestMethod]
    public async Task NoMatchUsesExactMessageAndDoesNotPersist()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var model = PageModelTestContext.CreateIndexModel(marketplace, new Dictionary<string, StringValues>
        {
            ["Listing.HomeownerName"] = "Host", ["Listing.Address"] = "123 Nowhere Rd",
            ["Listing.TotalSpaces"] = "1", ["Listing.GameId"] = catalog.GetGames()[0].Id.ToString(), ["Listing.PricePerSpot"] = "30"
        }, new FakeAddressGeocoder(_ => GeocodeResult.NotFound()));

        await model.OnPostListAsync();

        StringAssert.Contains(ModelErrors(model), "We couldn't find that address");
        Assert.AreEqual(0, store.Listings.Count);
    }

    [TestMethod]
    public async Task InAreaBoundaryAddressIsAccepted()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var model = PageModelTestContext.CreateIndexModel(marketplace, new Dictionary<string, StringValues>
        {
            ["Listing.HomeownerName"] = "Host", ["Listing.Address"] = "Boundary St",
            ["Listing.TotalSpaces"] = "1", ["Listing.GameId"] = catalog.GetGames()[0].Id.ToString(), ["Listing.PricePerSpot"] = "30"
        }, new FakeAddressGeocoder(_ => GeocodeResult.Found("BOUNDARY ST", DistanceCalculator.FountainSquareLatitude, DistanceCalculator.FountainSquareLongitude)));

        var result = await model.OnPostListAsync();

        Assert.IsInstanceOfType<RedirectToPageResult>(result);
        Assert.AreEqual(1, store.Listings.Count);
    }

    [TestMethod]
    public async Task UnavailableGeocoderShowsRetryMessageAndPreservesForm()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var model = PageModelTestContext.CreateIndexModel(marketplace, new Dictionary<string, StringValues>
        {
            ["Listing.HomeownerName"] = "Host", ["Listing.Address"] = "Temporary Failure St",
            ["Listing.TotalSpaces"] = "3", ["Listing.GameId"] = catalog.GetGames()[0].Id.ToString(), ["Listing.PricePerSpot"] = "45"
        }, new FakeAddressGeocoder(_ => GeocodeResult.Unavailable()));

        await model.OnPostListAsync();

        StringAssert.Contains(ModelErrors(model), "We couldn't check your address right now. Please try again.");
        Assert.AreEqual("Host", model.Listing.HomeownerName);
        Assert.AreEqual("Temporary Failure St", model.Listing.Address);
        Assert.AreEqual(3, model.Listing.TotalSpaces);
        Assert.AreEqual(0, store.Listings.Count);
    }

    [TestMethod]
    public async Task EmptyWhitespaceAddressShowsValidationAndDoesNotCallGeocoder()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var geocoder = new FakeAddressGeocoder();
        var model = PageModelTestContext.CreateIndexModel(marketplace, new Dictionary<string, StringValues>
        {
            ["Listing.HomeownerName"] = "Host", ["Listing.Address"] = "   ",
            ["Listing.TotalSpaces"] = "1", ["Listing.GameId"] = catalog.GetGames()[0].Id.ToString(), ["Listing.PricePerSpot"] = "30"
        }, geocoder);

        await model.OnPostListAsync();

        StringAssert.Contains(ModelErrors(model), "Enter your street address");
        Assert.AreEqual(0, geocoder.CallCount);
        Assert.AreEqual(0, store.Listings.Count);
    }

    [TestMethod]
    public async Task OutsideAreaDoesNotPersistAndKeepsFormValues()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var model = PageModelTestContext.CreateIndexModel(marketplace, new Dictionary<string, StringValues>
        {
            ["Listing.HomeownerName"] = "Host", ["Listing.Address"] = "Far Away",
            ["Listing.TotalSpaces"] = "2", ["Listing.GameId"] = catalog.GetGames()[0].Id.ToString(), ["Listing.PricePerSpot"] = "30"
        }, new FakeAddressGeocoder(_ => GeocodeResult.Found("FAR AWAY", DistanceCalculator.FountainSquareLatitude + 1, DistanceCalculator.FountainSquareLongitude)));

        await model.OnPostListAsync();

        StringAssert.Contains(ModelErrors(model), "QC Spot only lists driveways in the Cincinnati area");
        Assert.AreEqual("Host", model.Listing.HomeownerName);
        Assert.AreEqual(2, model.Listing.TotalSpaces);
        Assert.AreEqual(0, store.Listings.Count);
    }

    [TestMethod]
    public async Task BlankAddressStillShowsOtherFieldErrors()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var geocoder = new FakeAddressGeocoder();
        var model = PageModelTestContext.CreateIndexModel(marketplace, new Dictionary<string, StringValues>
        {
            ["Listing.HomeownerName"] = "Host", ["Listing.Address"] = "  ",
            ["Listing.TotalSpaces"] = "Invalid", ["Listing.GameId"] = catalog.GetGames()[0].Id.ToString(), ["Listing.PricePerSpot"] = "30"
        }, geocoder);

        await model.OnPostListAsync();

        var addressErrors = model.ModelState["Listing.Address"]!.Errors.Select(error => error.ErrorMessage).ToList();
        CollectionAssert.AreEqual(new[] { "Enter your street address" }, addressErrors);
        Assert.IsTrue(model.ModelState["Listing.TotalSpaces"]!.Errors.Count > 0, "the spaces error should show in the same pass");
        Assert.AreEqual(0, geocoder.CallCount);
        Assert.AreEqual(0, store.Listings.Count);
    }

    [TestMethod]
    [DataRow(4, 4)]
    [DataRow(8, 8)]
    [DataRow(0, 1)]
    [DataRow(-3, 1)]
    public void GeocoderTimeoutUsesConfiguredSeconds(int configured, int expected)
    {
        Assert.AreEqual(TimeSpan.FromSeconds(expected), GeocoderOptions.RequestTimeout(new GeocoderOptions { TimeoutSeconds = configured }));
    }

    [TestMethod]
    public async Task OutsideAreaResultFromGeocoderUsesAreaMessage()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var model = PageModelTestContext.CreateIndexModel(marketplace, ListingForm(catalog, "1 Columbus Ave"),
            new FakeAddressGeocoder(_ => GeocodeResult.OutsideArea("1 COLUMBUS AVE, COLUMBUS, OH", 39.96, -82.99)));

        await model.OnPostListAsync();

        StringAssert.Contains(ModelErrors(model), "QC Spot only lists driveways in the Cincinnati area");
        Assert.AreEqual(0, store.Listings.Count);
    }

    [TestMethod]
    public async Task ListingStoresRoundedDistanceAndShowsItInSuccessMessage()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        // About 1.38 miles north of Fountain Square.
        var model = PageModelTestContext.CreateIndexModel(marketplace, ListingForm(catalog, "412 Elm St"),
            new FakeAddressGeocoder(_ => GeocodeResult.Found("412 ELM ST, CINCINNATI, OH, 45220", 39.1218, -84.5120)));

        await model.OnPostListAsync();

        var listing = store.Listings.Single();
        Assert.AreEqual(1.38m, listing.WalkingDistance);
        Assert.AreEqual("Your parking spot is now listed at 412 ELM ST, CINCINNATI, OH, 45220 (1.4 miles from Fountain Square).",
            model.TempData["Success"]);
    }

    [TestMethod]
    public async Task ListingPassesRequestCancellationToGeocoder()
    {
        var catalog = new SeededHomeGameCatalog();
        var marketplace = new QcSpotMarketplace(new InMemoryQcSpotStore(catalog), catalog, NullLogger<QcSpotMarketplace>.Instance);
        var geocoder = new FakeAddressGeocoder();
        var model = PageModelTestContext.CreateIndexModel(marketplace, ListingForm(catalog, "412 Elm St"), geocoder);
        using var aborted = new CancellationTokenSource();
        model.HttpContext.RequestAborted = aborted.Token;
        aborted.Cancel();

        // A browser that went away cancels the lookup; it is not turned into the "try again" message.
        await Assert.ThrowsExceptionAsync<OperationCanceledException>(() => model.OnPostListAsync());
        Assert.AreEqual(aborted.Token, geocoder.LastCancellationToken);
    }

    [TestMethod]
    public void CancellationConfirmationIdIsBlankByDefault()
    {
        Assert.IsNull(new CancellationInput().ReservationId);
    }

    private static IndexModel CreateModel()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        return new IndexModel(new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance), new FakeAddressGeocoder());
    }

    private static Dictionary<string, StringValues> ListingForm(SeededHomeGameCatalog catalog, string address) => new()
    {
        ["Listing.HomeownerName"] = "Host", ["Listing.Address"] = address,
        ["Listing.TotalSpaces"] = "2", ["Listing.GameId"] = catalog.GetGames()[0].Id.ToString(), ["Listing.PricePerSpot"] = "30"
    };

    private static string ModelErrors(IndexModel model) =>
        string.Join(" ", model.ModelState.Values.SelectMany(value => value.Errors).Select(error => error.ErrorMessage));

    private sealed class TestTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();

        public void SaveTempData(HttpContext context, IDictionary<string, object> values)
        {
        }
    }
}
