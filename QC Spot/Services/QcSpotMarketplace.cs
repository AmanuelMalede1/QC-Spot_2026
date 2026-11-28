using QC_Spot.Models;

namespace QC_Spot.Services;

public sealed class QcSpotMarketplace : IQcSpotMarketplace
{
    private readonly IQcSpotStore _store;
    private readonly IHomeGameCatalog _catalog;
    private readonly IWeatherForecastProvider _weather;
    private readonly ILogger<QcSpotMarketplace> _logger;

    public QcSpotMarketplace(IQcSpotStore store, IHomeGameCatalog catalog, ILogger<QcSpotMarketplace> logger, IWeatherForecastProvider? weather = null)
    {
        _store = store;
        _catalog = catalog;
        // No weather provider means no forecast; never fall back to seeded weather (FR-015).
        _weather = weather ?? new EmptyWeatherForecastProvider();
        _logger = logger;
    }

    // Game cards and parking cards read the same forecast for a game (FR-007, FR-016).
    public WeatherForecast? GetGameForecast(Guid gameId) => _weather.GetForecast(gameId);

    public IReadOnlyList<HomeGame> GetUpcomingGames() => _store.Games.Where(game => game.IsActive && !game.IsCompleted).OrderBy(game => game.Start).ToList();

    public IReadOnlyList<ParkingSpotListing> GetOpenListings(Team? team = null) => _store.Listings
        .Where(listing => listing.IsOpen && _store.Games.Any(game => game.Id == listing.HomeGameId && game.IsActive && !game.IsCompleted && (!team.HasValue || game.Team == team.Value)))
        .OrderBy(listing => listing.WalkingDistance)
        .ThenBy(listing => listing.HomeGameId)
        .ToList();

    public IReadOnlyList<PublicSpotProjection> GetOpenSpotProjections(SpotSortOrder sortOrder) => GetOpenSpotProjections(null, sortOrder);

    // Filters by team (null = all teams), then applies the fan's sort. Closest first is the default order.
    public IReadOnlyList<PublicSpotProjection> GetOpenSpotProjections(Team? team = null, SpotSortOrder sortOrder = SpotSortOrder.ClosestFirst)
    {
        var spots = GetOpenListings(team).Select(ToProjection).ToList();

        return sortOrder switch
        {
            SpotSortOrder.PriceLowToHigh => spots.OrderBy(spot => spot.PricePerSpot).ThenBy(spot => spot.WalkingDistance).ThenBy(spot => spot.Game.Start).ThenBy(spot => spot.Id).ToList(),
            SpotSortOrder.PriceHighToLow => spots.OrderByDescending(spot => spot.PricePerSpot).ThenBy(spot => spot.WalkingDistance).ThenBy(spot => spot.Game.Start).ThenBy(spot => spot.Id).ToList(),
            _ => spots
        };
    }

    public bool TryCreateListing(string homeownerName, string address, int totalSpaces, decimal walkingDistance, Guid gameId, decimal price, out string? error)
        => TryCreateListing(homeownerName, address, totalSpaces, walkingDistance, gameId, price, string.Empty, null, null, out error);

    public bool TryCreateListing(string homeownerName, string address, int totalSpaces, decimal walkingDistance, Guid gameId, decimal price, string matchedAddress, double? latitude, double? longitude, out string? error)
    {
        if (string.IsNullOrWhiteSpace(homeownerName) || string.IsNullOrWhiteSpace(address) || totalSpaces <= 0 || walkingDistance < 0 || price < 0 || decimal.Round(price, 2) != price)
        {
            error = "Enter a name, address, positive space count, non-negative distance, and a valid price.";
            return false;
        }
        var game = _store.Games.SingleOrDefault(item => item.Id == gameId);
        if (game is null || !game.IsActive || game.IsCompleted)
        {
            error = "Choose an upcoming home game.";
            return false;
        }

        _store.AddListing(new ParkingSpotListing
        {
            HomeownerName = homeownerName.Trim(), Address = address.Trim(), TotalSpaces = totalSpaces,
            MatchedAddress = string.IsNullOrWhiteSpace(matchedAddress) ? null : matchedAddress.Trim(),
            Latitude = latitude, Longitude = longitude, WalkingDistance = walkingDistance,
            HomeGameId = gameId, PricePerSpot = price
        });
        _logger.LogInformation("Parking listing created for game {GameId} with {Spaces} spaces", gameId, totalSpaces);
        error = null;
        return true;
    }

    public bool TryReserve(Guid listingId, string fanName, string email, string licensePlate, out Reservation? reservation, out string? error)
    {
        var validEmail = false;
        try
        {
            var parsedEmail = new System.Net.Mail.MailAddress(email.Trim());
            validEmail = parsedEmail.Address.Equals(email.Trim(), StringComparison.OrdinalIgnoreCase);
        }
        catch (FormatException)
        {
            validEmail = false;
        }

        if (string.IsNullOrWhiteSpace(fanName) || !validEmail || string.IsNullOrWhiteSpace(licensePlate))
        {
            reservation = null;
            error = "Enter your name, a valid email address, and vehicle license plate.";
            return false;
        }
        if (!_store.TryReserve(listingId, fanName, email, licensePlate, out reservation))
        {
            _logger.LogWarning("Reservation conflict for listing {ListingId}", listingId);
            error = "That parking spot is no longer available.";
            return false;
        }
        _logger.LogInformation("Reservation created for listing {ListingId}", listingId);
        error = null;
        return true;
    }

    public bool TryCancel(Guid reservationId, string email, out string? error)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            error = "Enter the email address used to make the reservation.";
            return false;
        }

        return _store.TryCancel(reservationId, email, out error);
    }

    public bool TryRate(Guid reservationId, int stars, out string? error) => _store.TryAddRating(reservationId, stars, out error);
    public IReadOnlyList<Reservation> GetReservations() => _store.Reservations;

    public PublicSpotProjection? GetProjection(Guid listingId)
    {
        var listing = _store.Listings.SingleOrDefault(item => item.Id == listingId);
        return listing is null ? null : ToProjection(listing);
    }

    private PublicSpotProjection ToProjection(ParkingSpotListing listing)
    {
        var game = _store.Games.Single(item => item.Id == listing.HomeGameId);
        var ratings = _store.Ratings.Where(rating => rating.ListingId == listing.Id).ToList();
        // Geocoded listings measure from Fountain Square; older ones kept the homeowner's distance to the stadium.
        var distanceFrom = listing.Latitude is not null && listing.Longitude is not null
            ? DistanceCalculator.ReferencePointName
            : game.Stadium;
        return new PublicSpotProjection(listing.Id, listing.Address, listing.AvailableSpaces, listing.WalkingDistance, "miles", distanceFrom, listing.PricePerSpot, game, _weather.GetForecast(game.Id), ratings.Count == 0 ? null : ratings.Average(rating => rating.Stars), ratings.Count);
    }
}
