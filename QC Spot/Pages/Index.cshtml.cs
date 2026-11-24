using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QC_Spot.Models;
using QC_Spot.Services;

namespace QC_Spot.Pages;

public class IndexModel(IQcSpotMarketplace marketplace) : PageModel
{
    public const string ClosestSort = "distance";
    public const string PriceLowToHighSort = "price-asc";
    public const string PriceHighToLowSort = "price-desc";

    // Single source of truth for the sort query values and the enum they map to.
    private static readonly IReadOnlyDictionary<string, SpotSortOrder> SortOptions = new Dictionary<string, SpotSortOrder>
    {
        [ClosestSort] = SpotSortOrder.ClosestFirst,
        [PriceLowToHighSort] = SpotSortOrder.PriceLowToHigh,
        [PriceHighToLowSort] = SpotSortOrder.PriceHighToLow
    };

    public IReadOnlyList<HomeGame> UpcomingGames { get; private set; } = [];
    public IReadOnlyList<PublicSpotProjection> OpenSpots { get; private set; } = [];
    [BindProperty(SupportsGet = true)]
    public string? Sort { get; set; } = ClosestSort;
    public SpotSortOrder SortOrder { get; private set; } = SpotSortOrder.ClosestFirst;
    public IndexListingInput Listing { get; set; } = new();
    public ReservationInput Reservation { get; set; } = new();
    public CancellationInput Cancellation { get; set; } = new();
    public RatingInput Rating { get; set; } = new();
    public Reservation? ConfirmedReservation { get; private set; }

    public void OnGet() => LoadPage();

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
        return RedirectWithSort();
    }

    public async Task<IActionResult> OnPostReserve()
    {
        ClearOtherFormState("Reservation");
        await TryUpdateModelAsync(Reservation, "Reservation");
        if (Reservation.ListingId == Guid.Empty)
        {
            ModelState.AddModelError("Reservation.ListingId", "Choose a parking spot.");
        }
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

    public async Task<IActionResult> OnPostCancel()
    {
        ClearOtherFormState("Cancellation");
        await TryUpdateModelAsync(Cancellation, "Cancellation");
        var reservationId = Cancellation.ReservationId;
        if (reservationId is null)
        {
            ModelState.AddModelError("Cancellation.ReservationId", "Enter your reservation confirmation ID.");
            LoadPage();
            return Page();
        }
        if (!ModelState.IsValid)
        {
            LoadPage();
            return Page();
        }

        if (!marketplace.TryCancel(reservationId.Value, Cancellation.Email, out var error))
        {
            ModelState.AddModelError(string.Empty, error!);
            LoadPage();
            return Page();
        }

        TempData["Success"] = "Your parking reservation has been canceled.";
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
        return RedirectWithSort();
    }

    public int OpenCount(Guid gameId) => OpenSpots.Where(spot => spot.Game.Id == gameId).Sum(spot => spot.AvailableSpaces);

    private void LoadPage()
    {
        UpcomingGames = marketplace.GetUpcomingGames();
        ApplySort();
        OpenSpots = marketplace.GetOpenSpotProjections(SortOrder);
    }

    // Turns the sort query value into the enum; missing or unknown values fall back to closest first,
    // and Sort is rewritten to the canonical value so the dropdown and hidden fields stay consistent.
    private void ApplySort()
    {
        SortOrder = Sort is not null && SortOptions.TryGetValue(Sort, out var order) ? order : SpotSortOrder.ClosestFirst;
        Sort = SortOptions.First(option => option.Value == SortOrder).Key;
        // The select tag helper prefers the raw posted value in ModelState (e.g. "banana"),
        // so drop it and let the dropdown use the normalized Sort.
        ModelState.Remove(nameof(Sort));
    }

    // Post/Redirect/Get that keeps the fan's chosen sort in the URL.
    private RedirectToPageResult RedirectWithSort()
    {
        ApplySort();
        return RedirectToPage(new { sort = Sort });
    }

    private void ClearOtherFormState(string activePrefix)
    {
        foreach (var key in ModelState.Keys
                     .Where(key => key is "Reservation" or "Cancellation" or "Listing" or "Rating" ||
                                   key.StartsWith("Reservation.", StringComparison.Ordinal) ||
                                   key.StartsWith("Cancellation.", StringComparison.Ordinal) ||
                                   key.StartsWith("Listing.", StringComparison.Ordinal) ||
                                   key.StartsWith("Rating.", StringComparison.Ordinal))
                     .Where(key => !key.Equals(activePrefix, StringComparison.Ordinal) &&
                                   !key.StartsWith($"{activePrefix}.", StringComparison.Ordinal))
                     .ToList())
        {
            ModelState.Remove(key);
        }
    }
}
