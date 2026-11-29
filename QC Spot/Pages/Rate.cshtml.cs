using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QC_Spot.Services;

namespace QC_Spot.Pages;

// Rate a parking spot after the game with the reservation confirmation ID.
public class RateModel(IQcSpotMarketplace marketplace) : PageModel
{
    public RatingInput Rating { get; set; } = new();

    // The Rate link on a reservation confirmation passes the confirmation ID, so the form starts filled in.
    public void OnGet(Guid? id = null)
    {
        if (id is Guid reservationId)
        {
            Rating.ReservationId = reservationId;
        }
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
