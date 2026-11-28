using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using QC_Spot.Models;
using QC_Spot.Services;

namespace QC_Spot.Pages;

public class IndexModel(IQcSpotMarketplace marketplace, IAddressGeocoder addressGeocoder, NeighborhoodInsightsCatalog? neighborhoodInsights = null) : PageModel
{
    private readonly NeighborhoodInsightsCatalog insights = neighborhoodInsights ?? CreateFallbackCatalog();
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
    public NeighborhoodInsightsView NeighborhoodInsights { get; private set; } = new([], null, false, false);
    public string? NeighborhoodInsightsUpdatedAtEastern => NeighborhoodInsights.UpdatedAtUtc is DateTimeOffset value
        ? ScheduleTime.FormatEastern(value) + " ET"
        : null;
    [BindProperty(SupportsGet = true)]
    public string? Sort { get; set; } = ClosestSort;
    public SpotSortOrder SortOrder { get; private set; } = SpotSortOrder.ClosestFirst;

    // Raw "team" value from the URL or a hidden form field (e.g. ?team=Reds). Kept as a string so an
    // unknown value like ?team=Lakers never becomes a model-binding error; ApplyTeamFilter() parses it.
    [BindProperty(Name = "team", SupportsGet = true)]
    public string? TeamQuery { get; set; }
    // The parsed team filter; null means All teams.
    public Team? SelectedTeam { get; private set; }
    // Built from the Team enum so a new team shows up in the dropdown automatically.
    public IReadOnlyList<SelectListItem> TeamOptions { get; } = Enum.GetValues<Team>()
        .Select(team => new SelectListItem(team.DisplayName(), team.ToString()))
        .ToList();
    public string EmptySpotsMessage => SelectedTeam is null
        ? "No open spots are listed yet. Check back soon."
        : "No open spots for this team yet.";
    public IndexListingInput Listing { get; set; } = new();
    public ReservationInput Reservation { get; set; } = new();
    public CancellationInput Cancellation { get; set; } = new();
    public RatingInput Rating { get; set; } = new();
    public Reservation? ConfirmedReservation { get; private set; }
    private const string OutsideAreaMessage = "QC Spot only lists driveways in the Cincinnati area";
    private IReadOnlyList<PublicSpotProjection> _allOpenSpots = [];

    public void OnGet() => LoadPage();

    public async Task<IActionResult> OnPostListAsync()
    {
        ClearOtherFormState("Listing");
        await TryUpdateModelAsync(Listing, "Listing");
        // FR-006: a blank address gets its own message, and the geocoder is never called. Falling through to
        // the ModelState check below keeps the other field errors (price, spaces, game) visible in the same pass.
        if (string.IsNullOrWhiteSpace(Listing.Address))
        {
            ModelState.Remove("Listing.Address");
            ModelState.AddModelError("Listing.Address", "Enter your street address");
        }

        if (!ModelState.IsValid)
        {
            LoadPage();
            return Page();
        }

        // The request token stops the lookup if the browser goes away; that is not reported as a timeout.
        var geocode = await addressGeocoder.GeocodeAsync(Listing.Address, HttpContext?.RequestAborted ?? CancellationToken.None);
        var addressError = geocode.Status switch
        {
            GeocodeStatus.NotFound => "We couldn't find that address",
            GeocodeStatus.OutsideArea => OutsideAreaMessage,
            GeocodeStatus.Found when geocode.Latitude is not null && geocode.Longitude is not null && !string.IsNullOrWhiteSpace(geocode.MatchedAddress) => null,
            _ => "We couldn't check your address right now. Please try again."
        };
        if (addressError is not null)
        {
            ModelState.AddModelError("Listing.Address", addressError);
            LoadPage();
            return Page();
        }

        // The page checks the boundary too, so any IAddressGeocoder that only reports Found is still held to FR-005.
        var distance = DistanceCalculator.MilesFromFountainSquare(geocode.Latitude!.Value, geocode.Longitude!.Value);
        if (distance > DistanceCalculator.CincinnatiAreaMiles)
        {
            ModelState.AddModelError("Listing.Address", OutsideAreaMessage);
            LoadPage();
            return Page();
        }

        // WalkingDistance is stored with two decimals in Azure SQL; round here so both stores hold the same value.
        var miles = Math.Round((decimal)distance, 2, MidpointRounding.AwayFromZero);
        if (!marketplace.TryCreateListing(Listing.HomeownerName, Listing.Address, Listing.TotalSpaces, miles, Listing.GameId, Listing.PricePerSpot, geocode.MatchedAddress!, geocode.Latitude, geocode.Longitude, out var error))
        {
            ModelState.AddModelError(string.Empty, error!);
            LoadPage();
            return Page();
        }

        // FR-013: the success message after the redirect carries the matched address and the distance.
        TempData["Success"] = string.Create(CultureInfo.InvariantCulture,
            $"Your parking spot is now listed at {geocode.MatchedAddress} ({miles:0.0} miles from Fountain Square).");
        return RedirectWithFilters();
    }

    public async Task<IActionResult> OnPostReserveAsync()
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

    public async Task<IActionResult> OnPostCancelAsync()
    {
        ClearOtherFormState("Cancellation");
        await TryUpdateModelAsync(Cancellation, "Cancellation");
        if (!ModelState.IsValid)
        {
            LoadPage();
            return Page();
        }

        var reservationId = Cancellation.ReservationId!.Value;
        if (!marketplace.TryCancel(reservationId, Cancellation.Email, out var error))
        {
            ModelState.AddModelError(string.Empty, error!);
            LoadPage();
            return Page();
        }

        TempData["Success"] = "Your parking reservation has been canceled.";
        return RedirectWithFilters();
    }

    public async Task<IActionResult> OnPostRateAsync()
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
        return RedirectWithFilters();
    }

    // Game cards always count every open spot, so the team filter only narrows the parking list.
    public int OpenCount(Guid gameId) => _allOpenSpots.Where(spot => spot.Game.Id == gameId).Sum(spot => spot.AvailableSpaces);

    // Weather lines for a game card; parking cards use the same text via WeatherDisplay.
    public IReadOnlyList<string> WeatherLines(Guid gameId) => WeatherDisplay.Lines(marketplace.GetGameForecast(gameId));

    private void LoadPage()
    {
        UpcomingGames = marketplace.GetUpcomingGames();
        ApplySort();
        ApplyTeamFilter();
        OpenSpots = marketplace.GetOpenSpotProjections(SelectedTeam, SortOrder);
        _allOpenSpots = SelectedTeam is null ? OpenSpots : marketplace.GetOpenSpotProjections();
        NeighborhoodInsights = insights.Current;
    }

    private static NeighborhoodInsightsCatalog CreateFallbackCatalog() =>
        new(new UnavailableNeighborhoodInsightsClient(), new QC_Spot.Data.NeighborhoodInsightsSnapshotStore(null), TimeProvider.System, Microsoft.Extensions.Logging.Abstractions.NullLogger<NeighborhoodInsightsCatalog>.Instance);

    private sealed class UnavailableNeighborhoodInsightsClient : INeighborhoodInsightsClient
    {
        public Task<IReadOnlyList<NeighborhoodInsightFeedItem>?> GetInsightsAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<NeighborhoodInsightFeedItem>?>(null);
    }

    // Accepts only team names (case-insensitive), so ?team=reds works but ?team=Lakers or ?team=5 do not.
    public static Team? ParseTeam(string? value) =>
        Enum.GetValues<Team>().Cast<Team?>()
            .FirstOrDefault(team => string.Equals(team.ToString(), value?.Trim(), StringComparison.OrdinalIgnoreCase));

    // Unknown or missing values fall back to All teams, and TeamQuery is rewritten to the canonical
    // name so the dropdown, hidden fields, and redirects all agree.
    private void ApplyTeamFilter()
    {
        SelectedTeam = ParseTeam(TeamQuery);
        TeamQuery = SelectedTeam?.ToString();
        ModelState.Remove("team");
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

    // Post/Redirect/Get that keeps the fan's chosen sort and team filter in the URL.
    private RedirectToPageResult RedirectWithFilters()
    {
        ApplySort();
        ApplyTeamFilter();
        return RedirectToPage(new { sort = Sort, team = TeamQuery });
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
