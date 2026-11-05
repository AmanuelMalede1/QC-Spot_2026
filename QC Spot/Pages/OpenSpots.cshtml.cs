using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QC_Spot.Models;
using QC_Spot.Services;

namespace QC_Spot.Pages;

public sealed class OpenSpotsModel(IQcSpotMarketplace marketplace) : PageModel
{
    public IActionResult OnGet()
    {
        var response = new OpenSpotsFeedResponse(marketplace.GetOpenSpotProjections());
        return new JsonResult(response);
    }
}
