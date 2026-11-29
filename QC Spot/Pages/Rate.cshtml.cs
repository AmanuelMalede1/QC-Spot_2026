using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QC_Spot.Services;

namespace QC_Spot.Pages;

// Rate a parking spot after the game with the reservation confirmation ID.
public class RateModel(IQcSpotMarketplace marketplace) : PageModel
{
    public RatingInput Rating { get; set; } = new();

    // The confirmation on Find parking links here with ?id=, so the fan doesn't have to copy the ID by hand.
    public void OnGet(Guid? id)
    {
        Rating.ReservationId = id ?? Guid.Empty;
        ModelState.Clear();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        // Validate explicitly too: when a request leaves the fields out entirely, binding skips validation.
        var bound = await TryUpdateModelAsync(Rating, "Rating");
        var valid = TryValidateModel(Rating, "Rating");
        string? error = null;
        if (!bound || !valid || !marketplace.TryRate(Rating.ReservationId, Rating.Stars, out error))
        {
            if (!string.IsNullOrWhiteSpace(error)) ModelState.AddModelError(string.Empty, error);
            return Page();
        }

        TempData["Success"] = "Thanks for rating this parking spot.";
        return RedirectToPage();
    }
}
