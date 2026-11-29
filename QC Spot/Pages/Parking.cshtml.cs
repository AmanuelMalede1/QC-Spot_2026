using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using QC_Spot.Models;
using QC_Spot.Services;

namespace QC_Spot.Pages;

// Find parking: the team filter and sort, the open spots with their reserve forms, and neighborhood insights.
public class ParkingModel(IQcSpotMarketplace marketplace, NeighborhoodInsightsCatalog? neighborhoodInsights = null) : PageModel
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

    public IReadOnlyList<PublicSpotProjection> OpenSpots { get; private set; } = [];
    public NeighborhoodInsightsView NeighborhoodInsights { get; private set; } = new([], null, false, false);
    public string? NeighborhoodInsightsUpdatedAtEastern => NeighborhoodInsights.UpdatedAtUtc is DateTimeOffset value
        ? ScheduleTime.FormatEastern(value)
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
    // Shown at the end of the filter bar, e.g. "2 spots" or "1 Reds spot".
    public string SpotCountText
    {
        get
        {
            var team = SelectedTeam is Team selected ? selected.DisplayName() + " " : string.Empty;
            return OpenSpots.Count == 1 ? $"1 {team}spot" : $"{OpenSpots.Count} {team}spots";
        }
    }
    public const string ConfirmationIdKey = "ConfirmationId";
    public ReservationInput Reservation { get; set; } = new();
    // The confirmation from the last successful reservation, carried across the redirect in TempData.
    public Guid? ConfirmationId { get; private set; }
    // The spot whose reserve form failed validation; only that card shows the entered values and field errors.
    public Guid? FailedListingId { get; private set; }

    public void OnGet()
    {
        // TempData needs a request; page models built directly (e.g. in unit tests) have none.
        var stored = PageContext.HttpContext is null ? null : TempData[ConfirmationIdKey];
        // The cookie TempData serializer turns a GUID-shaped string back into a Guid, so accept either form.
        ConfirmationId = stored switch
        {
            Guid id => id,
            string value when Guid.TryParse(value, out var parsed) => parsed,
            _ => null
        };
        LoadPage();
    }

    public async Task<IActionResult> OnPostReserveAsync()
    {
        // Validate explicitly too: when a request leaves the fields out entirely, binding skips validation.
        await TryUpdateModelAsync(Reservation, "Reservation");
        TryValidateModel(Reservation, "Reservation");
        if (Reservation.ListingId == Guid.Empty)
        {
            ModelState.AddModelError(string.Empty, "Choose a parking spot.");
        }
        else if (marketplace.GetProjection(Reservation.ListingId) is null)
        {
            ModelState.AddModelError(string.Empty, "That parking spot is no longer available.");
        }
        if (!ModelState.IsValid)
        {
            return FailedReservation();
        }

        if (!marketplace.TryReserve(Reservation.ListingId, Reservation.FanName, Reservation.Email, Reservation.LicensePlate, out var reservation, out var error))
        {
            ModelState.AddModelError(string.Empty, error!);
            return FailedReservation();
        }

        // Post/Redirect/Get: refreshing the confirmation must not post the form again and book a second space.
        TempData["Success"] = "Your parking spot is reserved. Save your confirmation details for rating after the game.";
        TempData[ConfirmationIdKey] = reservation!.Id.ToString();
        ApplySort();
        ApplyTeamFilter();
        return RedirectToPage(new { sort = Sort, team = TeamQuery });
    }

    // The first error for one reserve-form field, shown only on the card that was submitted.
    public string? FieldError(Guid spotId, string field) =>
        spotId == FailedListingId && ModelState.TryGetValue($"Reservation.{field}", out var entry)
            ? entry.Errors.Select(item => item.ErrorMessage).FirstOrDefault()
            : null;

    private PageResult FailedReservation()
    {
        FailedListingId = Reservation.ListingId;
        LoadPage();
        return Page();
    }

    // Accepts only team names (case-insensitive), so ?team=reds works but ?team=Lakers or ?team=5 do not.
    public static Team? ParseTeam(string? value) =>
        Enum.GetValues<Team>().Cast<Team?>()
            .FirstOrDefault(team => string.Equals(team.ToString(), value?.Trim(), StringComparison.OrdinalIgnoreCase));

    private void LoadPage()
    {
        ApplySort();
        ApplyTeamFilter();
        OpenSpots = marketplace.GetOpenSpotProjections(SelectedTeam, SortOrder);
        NeighborhoodInsights = insights.Current;
    }

    // Unknown or missing values fall back to All teams, and TeamQuery is rewritten to the canonical
    // name so the dropdown and hidden fields agree.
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

    private static NeighborhoodInsightsCatalog CreateFallbackCatalog() =>
        new(new UnavailableNeighborhoodInsightsClient(), new QC_Spot.Data.NeighborhoodInsightsSnapshotStore(null), TimeProvider.System, Microsoft.Extensions.Logging.Abstractions.NullLogger<NeighborhoodInsightsCatalog>.Instance);

    private sealed class UnavailableNeighborhoodInsightsClient : INeighborhoodInsightsClient
    {
        public Task<IReadOnlyList<NeighborhoodInsightFeedItem>?> GetInsightsAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<NeighborhoodInsightFeedItem>?>(null);
    }
}
