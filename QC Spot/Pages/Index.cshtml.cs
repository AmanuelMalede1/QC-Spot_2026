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

    public IReadOnlyList<HomeGame> UpcomingGames { get; private set; } = [];
    public IReadOnlyList<PublicSpotProjection> OpenSpots { get; private set; } = [];
    [BindProperty(SupportsGet = true)]
    public string? Sort { get; set; } = ClosestSort;
    public SpotSortOrder SortOrder { get; private set; } = SpotSortOrder.ClosestFirst;
    [BindProperty]
    public IndexListingInput Listing { get; set; } = new();
    [BindProperty]
    public ReservationInput Reservation { get; set; } = new();
    [BindProperty]
    public RatingInput Rating { get; set; } = new();
    public Reservation? ConfirmedReservation { get; private set; }

    public void OnGet() => LoadPage();

    public IActionResult OnPostList()
    {
        RemoveModelStateForOtherForms("Listing");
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

    public IActionResult OnPostReserve()
    {
        RemoveModelStateForOtherForms("Reservation");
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

    public IActionResult OnPostRate()
    {
        RemoveModelStateForOtherForms("Rating");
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
        SortOrder = Sort switch
        {
            PriceLowToHighSort => SpotSortOrder.PriceLowToHigh,
            PriceHighToLowSort => SpotSortOrder.PriceHighToLow,
            _ => SpotSortOrder.ClosestFirst
        };
        Sort = SortOrder switch
        {
            SpotSortOrder.PriceLowToHigh => PriceLowToHighSort,
            SpotSortOrder.PriceHighToLow => PriceHighToLowSort,
            _ => ClosestSort
        };
        OpenSpots = marketplace.GetOpenSpotProjections(SortOrder);
    }

    private void RemoveModelStateForOtherForms(string formPrefix)
    {
        foreach (var key in ModelState.Keys.Where(key => !key.StartsWith($"{formPrefix}.", StringComparison.Ordinal)))
        {
            ModelState.Remove(key);
        }
    }
}
