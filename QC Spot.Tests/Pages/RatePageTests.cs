using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Primitives;
using QC_Spot.Services;
using static QC_Spot.Tests.Pages.PageModelTestContext;

namespace QC_Spot.Tests.Pages;

[TestClass]
public sealed class RatePageTests
{
    [TestMethod]
    public async Task UnknownReservationProducesRatingError()
    {
        var model = CreateRateModel(CreateMarketplace().Marketplace, new Dictionary<string, StringValues>
        {
            ["Rating.ReservationId"] = Guid.NewGuid().ToString(),
            ["Rating.Stars"] = "5"
        });

        var result = await model.OnPostAsync();

        Assert.IsInstanceOfType<PageResult>(result);
        Assert.IsFalse(model.ModelState.IsValid);
        StringAssert.Contains(ModelErrors(model), "reservation");
    }

    [TestMethod]
    public async Task OutOfRangeStarsAreRejected()
    {
        var model = CreateRateModel(CreateMarketplace().Marketplace, new Dictionary<string, StringValues>
        {
            ["Rating.ReservationId"] = Guid.NewGuid().ToString(),
            ["Rating.Stars"] = "6"
        });

        var result = await model.OnPostAsync();

        Assert.IsInstanceOfType<PageResult>(result);
        Assert.IsFalse(model.ModelState.IsValid);
    }

    [TestMethod]
    public async Task RatingWithMissingFieldsShowsValidationErrors()
    {
        var model = CreateRateModel(CreateMarketplace().Marketplace, new Dictionary<string, StringValues>());

        var result = await model.OnPostAsync();

        Assert.IsInstanceOfType<PageResult>(result);
        Assert.IsFalse(model.ModelState.IsValid);
    }

    [TestMethod]
    public async Task RatingAfterTheGameIsSavedAndRedirectsToRatePage()
    {
        var (catalog, marketplace) = CreateMarketplace();
        var game = catalog.GetGames()[0];
        Assert.IsTrue(marketplace.TryCreateListing("Host", "123 Main St", 1, .5m, game.Id, 20m, out var listError), listError);
        var listing = marketplace.GetOpenListings().Single();
        Assert.IsTrue(marketplace.TryReserve(listing.Id, "Fan", "fan@example.com", "ABC123", out var reservation, out var reserveError), reserveError);
        game.Start = DateTimeOffset.Now.AddHours(-4);
        var model = CreateRateModel(marketplace, new Dictionary<string, StringValues>
        {
            ["Rating.ReservationId"] = reservation!.Id.ToString(),
            ["Rating.Stars"] = "4"
        });

        var result = await model.OnPostAsync() as RedirectToPageResult;

        Assert.IsNotNull(result, ModelErrors(model));
        Assert.IsNull(result.PageName);
        Assert.AreEqual("Thanks for rating this parking spot.", model.TempData["Success"]);
        Assert.AreEqual(4, marketplace.GetProjection(listing.Id)!.AverageRating);
    }

    [TestMethod]
    public void RatePageFillsInTheConfirmationIdFromTheLink()
    {
        // Review item 4: the confirmation on Find parking links here with ?id=.
        var id = Guid.NewGuid();
        var model = AttachGet(new QC_Spot.Pages.RateModel(CreateMarketplace().Marketplace), $"?id={id}");

        model.OnGet(id);

        Assert.AreEqual(id, model.Rating.ReservationId);
    }

    [TestMethod]
    public void RatePageShowsOnlyTheRatingForm()
    {
        var page = ReadPage("Rate.cshtml");

        StringAssert.Contains(page, "asp-for=\"Rating.ReservationId\"");
        StringAssert.Contains(page, "asp-for=\"Rating.Stars\"");
        Assert.AreEqual(1, page.Split("<form").Length - 1, "The Rate page has exactly one form.");
        Assert.IsFalse(page.Contains("Cancellation.", StringComparison.Ordinal));
    }

    private static (SeededHomeGameCatalog Catalog, QcSpotMarketplace Marketplace) CreateMarketplace()
    {
        var catalog = new SeededHomeGameCatalog();
        return (catalog, new QcSpotMarketplace(new InMemoryQcSpotStore(catalog), catalog, NullLogger<QcSpotMarketplace>.Instance));
    }
}
