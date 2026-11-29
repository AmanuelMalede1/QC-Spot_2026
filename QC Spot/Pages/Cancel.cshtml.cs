using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QC_Spot.Services;

namespace QC_Spot.Pages;

// Cancel a reservation with its confirmation ID and booking email (feature 001).
public class CancelModel(IQcSpotMarketplace marketplace) : PageModel
{
    public CancellationInput Cancellation { get; set; } = new();

    // The Cancel link on a reservation confirmation passes the confirmation ID, so the form starts filled in.
    public void OnGet(Guid? id = null)
    {
        if (id is Guid reservationId)
        {
            Cancellation.ReservationId = reservationId;
        }
    }

    public async Task<IActionResult> OnPostAsync()
    {
        // Validate explicitly too: when a request leaves the fields out entirely, binding skips validation
        // and the [Required] confirmation ID would otherwise reach .Value as null.
        var bound = await TryUpdateModelAsync(Cancellation, "Cancellation");
        var valid = TryValidateModel(Cancellation, "Cancellation");
        if (!bound || !valid)
        {
            return Page();
        }

        if (!marketplace.TryCancel(Cancellation.ReservationId!.Value, Cancellation.Email, out var error))
        {
            ModelState.AddModelError(string.Empty, error!);
            return Page();
        }

        TempData["Success"] = "Your parking reservation has been canceled.";
        return RedirectToPage();
    }
}
