using QC_Spot.Models;

namespace QC_Spot.Services;

public interface IQcSpotStore
{
    IReadOnlyList<HomeGame> Games { get; }
    IReadOnlyList<ParkingSpotListing> Listings { get; }
    IReadOnlyList<Reservation> Reservations { get; }
    IReadOnlyList<Rating> Ratings { get; }
    void AddListing(ParkingSpotListing listing);
    bool TryReserve(Guid listingId, string fanName, string email, string licensePlate, out Reservation? reservation);
    bool TryCancel(Guid reservationId, string email, out string? error);
    bool TryAddRating(Guid reservationId, int stars, out string? error);
}
