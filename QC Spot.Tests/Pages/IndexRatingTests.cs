using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.RazorPages.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using QC_Spot.Pages;
using QC_Spot.Services;

namespace QC_Spot.Tests.Pages;

[TestClass]
public sealed class IndexRatingTests
{
    [TestMethod]
    public async Task UnknownReservationProducesRatingError()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var model = new IndexModel(new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance));
        ConfigurePageContext(model);
        model.Rating.ReservationId = Guid.NewGuid();
        model.Rating.Stars = 5;

        await model.OnPostRate();

        Assert.IsFalse(model.ModelState.IsValid);
        StringAssert.Contains(string.Join(" ", model.ModelState.Values.SelectMany(value => value.Errors).Select(error => error.ErrorMessage)), "reservation");
    }

    private static void ConfigurePageContext(IndexModel model)
    {
        var context = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddLogging().AddMvcCore().AddDataAnnotations().Services.BuildServiceProvider()
        };
        model.PageContext = new PageContext(
            new Microsoft.AspNetCore.Mvc.ActionContext(
                context,
                new Microsoft.AspNetCore.Routing.RouteData(),
                new PageActionDescriptor(),
                new ModelStateDictionary()));
    }
}
