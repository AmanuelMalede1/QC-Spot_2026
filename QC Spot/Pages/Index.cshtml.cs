using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Primitives;
using QC_Spot.Models;
using QC_Spot.Services;

namespace QC_Spot.Pages;

// Home: upcoming home games and the "Have a spot to share?" listing form.
public class IndexModel(IQcSpotMarketplace marketplace, IAddressGeocoder addressGeocoder) : PageModel
{
    public IReadOnlyList<HomeGame> UpcomingGames { get; private set; } = [];
    public IndexListingInput Listing { get; set; } = new();
    private const string OutsideAreaMessage = "QC Spot only lists driveways in the Cincinnati area";
    private IReadOnlyList<PublicSpotProjection> _allOpenSpots = [];

    public IActionResult OnGet()
    {
        // Links shared before the site had separate pages filtered parking on the home page
        // (e.g. /?team=Reds&sort=price-asc). FR-009: send them to Find parking with the same values.
        var query = HttpContext?.Request.Query;
        if (query is not null && (query.ContainsKey("team") || query.ContainsKey("sort")))
        {
            return RedirectToPage("/Parking", new { sort = NullIfEmpty(query["sort"]), team = NullIfEmpty(query["team"]) });
        }

        LoadPage();
        return Page();
    }

    public async Task<IActionResult> OnPostListAsync()
    {
        await TryUpdateModelAsync(Listing, "Listing");
        // FR-006 (005): a blank address gets its own message, and the geocoder is never called. Falling through to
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

        // FR-013 (005): the success message carries the matched address and the distance.
        // FR-007 (007): the homeowner lands on Find parking, where the new spot appears in the open spots list.
        TempData["Success"] = string.Create(CultureInfo.InvariantCulture,
            $"Your parking spot is now listed at {geocode.MatchedAddress} ({miles:0.0} miles from Fountain Square).");
        return RedirectToPage("/Parking");
    }

    // Game cards count every open spot for the game.
    public int OpenCount(Guid gameId) => _allOpenSpots.Where(spot => spot.Game.Id == gameId).Sum(spot => spot.AvailableSpaces);

    // Weather lines for a game card; parking cards use the same text via WeatherDisplay.
    public IReadOnlyList<string> WeatherLines(Guid gameId) => WeatherDisplay.Lines(marketplace.GetGameForecast(gameId));

    private void LoadPage()
    {
        UpcomingGames = marketplace.GetUpcomingGames();
        _allOpenSpots = marketplace.GetOpenSpotProjections();
    }

    private static string? NullIfEmpty(StringValues value) =>
        StringValues.IsNullOrEmpty(value) ? null : value.ToString();
}
