using QC_Spot.Models;

namespace QC_Spot.Services;

public interface IQcSpotMarketplace
{
    IReadOnlyList<HomeGame> GetUpcomingGames();
    WeatherForecast? GetGameForecast(Guid gameId);
    IReadOnlyList<ParkingSpotListing> GetOpenListings(Team? team = null);
    IReadOnlyList<PublicSpotProjection> GetOpenSpotProjections(Team? team = null, SpotSortOrder sortOrder = SpotSortOrder.ClosestFirst);
    IReadOnlyList<PublicSpotProjection> GetOpenSpotProjections(SpotSortOrder sortOrder);
    bool TryCreateListing(string homeownerName, string address, int totalSpaces, decimal walkingDistance, Guid gameId, decimal price, out string? error);
    bool TryCreateListing(string homeownerName, string address, int totalSpaces, decimal walkingDistance, Guid gameId, decimal price, string matchedAddress, double? latitude, double? longitude, out string? error);
    bool TryReserve(Guid listingId, string fanName, string email, string licensePlate, out Reservation? reservation, out string? error);
    bool TryCancel(Guid reservationId, string email, out string? error);
    bool TryRate(Guid reservationId, int stars, out string? error);
    PublicSpotProjection? GetProjection(Guid listingId);
    IReadOnlyList<Reservation> GetReservations();
}
