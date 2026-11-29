using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using QC_Spot.Pages;
using QC_Spot.Services;

namespace QC_Spot.Tests.Pages;

// Gives a page model the request, model state, value providers, and TempData that the Razor Pages pipeline
// would, so handlers can be called directly with posted form values (or a GET query string).
internal static class PageModelTestContext
{
    public static IndexModel CreateIndexModel(IQcSpotMarketplace marketplace, Dictionary<string, StringValues> form, IAddressGeocoder? geocoder = null) =>
        Attach(new IndexModel(marketplace, geocoder ?? new FakeAddressGeocoder()), form);

    public static ParkingModel CreateParkingModel(IQcSpotMarketplace marketplace, Dictionary<string, StringValues> form) =>
        Attach(new ParkingModel(marketplace), form);

    public static CancelModel CreateCancelModel(IQcSpotMarketplace marketplace, Dictionary<string, StringValues> form) =>
        Attach(new CancelModel(marketplace), form);

    public static RateModel CreateRateModel(IQcSpotMarketplace marketplace, Dictionary<string, StringValues> form) =>
        Attach(new RateModel(marketplace), form);

    // A GET request with a query string, e.g. "?team=Reds&sort=price-asc".
    public static T AttachGet<T>(T model, string queryString) where T : PageModel
    {
        Attach(model, []);
        model.HttpContext.Request.Method = "GET";
        model.HttpContext.Request.QueryString = new QueryString(queryString);
        return model;
    }

    public static T Attach<T>(T model, Dictionary<string, StringValues> form) where T : PageModel
    {
        var services = new ServiceCollection();
        services.AddLogging();
        // DataAnnotations, as AddRazorPages registers in the app, so [Required]/[Range] run in handler tests too.
        services.AddMvcCore().AddDataAnnotations();
        var serviceProvider = services.BuildServiceProvider();
        var httpContext = new DefaultHttpContext { RequestServices = serviceProvider };
        httpContext.Request.Method = "POST";
        httpContext.Request.ContentType = "application/x-www-form-urlencoded";
        httpContext.Request.Form = new FormCollection(form);
        var actionContext = new ActionContext(httpContext, new RouteData(), new PageActionDescriptor(), new ModelStateDictionary());
        model.PageContext = new PageContext(actionContext)
        {
            ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), actionContext.ModelState),
            ValueProviderFactories = serviceProvider.GetRequiredService<IOptions<MvcOptions>>().Value.ValueProviderFactories
        };
        model.TempData = new TempDataDictionary(httpContext, new EmptyTempDataProvider());
        return model;
    }

    public static string ModelErrors(PageModel model) =>
        string.Join(" ", model.ModelState.Values.SelectMany(value => value.Errors).Select(error => error.ErrorMessage));

    public static string ReadPage(string name)
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../QC Spot"));
        return File.ReadAllText(Path.Combine(root, "Pages", name));
    }

    private sealed class EmptyTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();

        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }
}
