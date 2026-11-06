using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Mvc.ViewFeatures.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.RazorPages.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using QC_Spot.Models;
using QC_Spot.Pages;
using QC_Spot.Services;

namespace QC_Spot.Tests.Pages;

[TestClass]
public sealed class IndexListingTests
{
    [TestMethod]
    public void GetLoadsGamesAndOpenSpots()
    {
        var model = CreateModel();
        model.OnGet();
        Assert.IsTrue(model.UpcomingGames.Count > 0);
        Assert.AreEqual(0, model.OpenSpots.Count);
    }

    [TestMethod]
    public async Task InvalidListingDoesNotCreateListing()
    {
        var model = CreateModel();
        ConfigurePageContext(model);
        model.ModelState.AddModelError("Listing.TotalSpaces", "Required");
        await model.OnPostList();
        Assert.AreEqual(0, model.OpenSpots.Count);
    }

    [TestMethod]
    public async Task ListingFormValuesAreBoundAndCreateListing()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var model = new IndexModel(new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance));
        var game = catalog.GetGames()[0];
        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethods.Post;
        context.Request.ContentType = "application/x-www-form-urlencoded";
        context.RequestServices = new ServiceCollection()
            .AddLogging()
            .AddMvcCore()
            .AddDataAnnotations()
            .Services
            .BuildServiceProvider();
        var form = new FormCollection(new Dictionary<string, Microsoft.Extensions.Primitives.StringValues>
        {
            ["Listing.HomeownerName"] = "Test homeowner",
            ["Listing.Address"] = "123 Main St",
            ["Listing.TotalSpaces"] = "2",
            ["Listing.WalkingDistance"] = "0.4",
            ["Listing.GameId"] = game.Id.ToString(),
            ["Listing.PricePerSpot"] = "25"
        });
        context.Request.Form = form;
        model.PageContext = CreatePageContext(context);
        model.PageContext.ValueProviderFactories.Add(new Microsoft.AspNetCore.Mvc.ModelBinding.FormValueProviderFactory());
        model.TempData = new TempDataDictionary(context, new TestTempDataProvider());

        var result = await model.OnPostList();

        Assert.AreEqual(1, store.Listings.Count);
        Assert.AreEqual("123 Main St", store.Listings[0].Address);
    }

    private static IndexModel CreateModel()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        return new IndexModel(new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance));
    }

    private static void ConfigurePageContext(IndexModel model)
    {
        var context = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddLogging().AddMvcCore().AddDataAnnotations().Services.BuildServiceProvider()
        };
        model.PageContext = CreatePageContext(context);
    }

    private static Microsoft.AspNetCore.Mvc.RazorPages.PageContext CreatePageContext(HttpContext context) =>
        new(new Microsoft.AspNetCore.Mvc.ActionContext(
            context,
            new Microsoft.AspNetCore.Routing.RouteData(),
            new Microsoft.AspNetCore.Mvc.RazorPages.PageActionDescriptor(),
            new ModelStateDictionary()));

    private sealed class TestTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object?> LoadTempData(HttpContext context) => new Dictionary<string, object?>();

        public void SaveTempData(HttpContext context, IDictionary<string, object?> values)
        {
        }
    }
}
