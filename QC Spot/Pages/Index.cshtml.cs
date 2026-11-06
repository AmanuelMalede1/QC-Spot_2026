using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QC_Spot.Models;
using QC_Spot.Services;

namespace QC_Spot.Pages;

public class IndexModel(IQcSpotMarketplace marketplace) : PageModel
{
    public IReadOnlyList<HomeGame> UpcomingGames { get; private set; } = [];
    public IReadOnlyList<PublicSpotProjection> OpenSpots { get; private set; } = [];
    [BindProperty(SupportsGet = true)]
    public Team? Team { get; set; }
    public IndexListingInput Listing { get; set; } = new();
    public ReservationInput Reservation { get; set; } = new();
    public RatingInput Rating { get; set; } = new();
    public Reservation? ConfirmedReservation { get; private set; }

    public void OnGet()
    {
        NormalizeTeamSelection();
        LoadPage();
    }

    public async Task<IActionResult> OnPostList()
    {
        ClearOtherFormState("Listing");
        await TryUpdateModelAsync(Listing, "Listing");
        if (!ModelState.IsValid)
        {
            LoadPage();
            return Page();
        }

        if (!marketplace.TryCreateListing(Listing.HomeownerName, Listing.Address, Listing.TotalSpaces, Listing.WalkingDistance, Listing.GameId, Listing.PricePerSpot, out var error))
        {
            ModelState.AddModelError(string.Empty, error!);
            LoadPage();
            return Page();
        }

        TempData["Success"] = "Your parking spot is now listed.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostReserve()
    {
        ClearOtherFormState("Reservation");
        await TryUpdateModelAsync(Reservation, "Reservation");
        if (marketplace.GetProjection(Reservation.ListingId) is null)
        {
            ModelState.AddModelError(string.Empty, "That parking spot is no longer available.");
        }
        if (!ModelState.IsValid)
        {
            LoadPage();
            return Page();
        }

        if (!marketplace.TryReserve(Reservation.ListingId, Reservation.FanName, Reservation.Email, Reservation.LicensePlate, out var reservation, out var error))
        {
            ModelState.AddModelError(string.Empty, error!);
            LoadPage();
            return Page();
        }

        ConfirmedReservation = reservation;
        TempData["Success"] = "Your parking spot is reserved. Save your confirmation details for rating after the game.";
        LoadPage();
        return Page();
    }

    public async Task<IActionResult> OnPostRate()
    {
        ClearOtherFormState("Rating");
        await TryUpdateModelAsync(Rating, "Rating");
        string? error = null;
        if (!ModelState.IsValid || !marketplace.TryRate(Rating.ReservationId, Rating.Stars, out error))
        {
            if (!string.IsNullOrWhiteSpace(error)) ModelState.AddModelError(string.Empty, error);
            LoadPage();
            return Page();
        }

        TempData["Success"] = "Thanks for rating this parking spot.";
        return RedirectToPage();
    }

    public int OpenCount(Guid gameId) => OpenSpots.Where(spot => spot.Game.Id == gameId).Sum(spot => spot.AvailableSpaces);

    private void LoadPage()
    {
        UpcomingGames = marketplace.GetUpcomingGames();
        OpenSpots = marketplace.GetOpenSpotProjections(Team);
    }

    private void NormalizeTeamSelection()
    {
        if (ModelState.TryGetValue(nameof(Team), out var entry) && entry.Errors.Count > 0)
        {
            Team = null;
            ModelState.Remove(nameof(Team));
        }
    }

    private void ClearOtherFormState(string activePrefix)
    {
        foreach (var key in ModelState.Keys
                     .Where(key => key is "Listing" or "Reservation" or "Rating" ||
                                   key.StartsWith("Listing.", StringComparison.Ordinal) ||
                                   key.StartsWith("Reservation.", StringComparison.Ordinal) ||
                                   key.StartsWith("Rating.", StringComparison.Ordinal))
                     .Where(key => !key.Equals(activePrefix, StringComparison.Ordinal) &&
                                   !key.StartsWith($"{activePrefix}.", StringComparison.Ordinal))
                     .ToList())
        {
            ModelState.Remove(key);
        }
    }
}
