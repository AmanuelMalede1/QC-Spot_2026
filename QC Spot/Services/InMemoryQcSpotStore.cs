using QC_Spot.Models;

namespace QC_Spot.Services;

public sealed class InMemoryQcSpotStore : IQcSpotStore
{
    private readonly object _sync = new();
    private readonly List<HomeGame> _games;
    private readonly List<ParkingSpotListing> _listings = [];
    private readonly List<Reservation> _reservations = [];
    private readonly List<Rating> _ratings = [];

    public InMemoryQcSpotStore(IHomeGameCatalog catalog) => _games = catalog.GetGames().ToList();

    public IReadOnlyList<HomeGame> Games { get { lock (_sync) return _games.ToList(); } }
    public IReadOnlyList<ParkingSpotListing> Listings { get { lock (_sync) return _listings.ToList(); } }
    public IReadOnlyList<Reservation> Reservations { get { lock (_sync) return _reservations.ToList(); } }
    public IReadOnlyList<Rating> Ratings { get { lock (_sync) return _ratings.ToList(); } }

    public void AddListing(ParkingSpotListing listing)
    {
        lock (_sync) _listings.Add(listing);
    }

    public bool TryReserve(Guid listingId, string fanName, string email, string licensePlate, out Reservation? reservation)
    {
        lock (_sync)
        {
            var listing = _listings.SingleOrDefault(item => item.Id == listingId);
            var game = listing is null ? null : _games.SingleOrDefault(item => item.Id == listing.HomeGameId);
            if (listing is null || game is null || game.IsCompleted || !listing.IsOpen)
            {
                reservation = null;
                return false;
            }

            listing.ReservedSpaces++;
            reservation = new Reservation
            {
                ListingId = listingId,
                FanName = fanName.Trim(),
                Email = email.Trim(),
                LicensePlate = licensePlate.Trim(),
                PriceAtConfirmation = listing.PricePerSpot
            };
            _reservations.Add(reservation);
            return true;
        }
    }

    public bool TryCancel(Guid reservationId, string email, out string? error)
    {
        lock (_sync)
        {
            var reservation = _reservations.SingleOrDefault(item => item.Id == reservationId);
            if (reservation is null || reservation.IsCanceled ||
                string.IsNullOrWhiteSpace(email) ||
                !string.Equals(reservation.Email, email.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                error = "We couldn't find an active reservation matching those details.";
                return false;
            }

            var listing = _listings.SingleOrDefault(item => item.Id == reservation.ListingId);
            var game = listing is null ? null : _games.SingleOrDefault(item => item.Id == listing.HomeGameId);
            if (listing is null || game is null || listing.ReservedSpaces <= 0)
            {
                error = "This reservation can no longer be canceled.";
                return false;
            }

            if (game.Start <= DateTimeOffset.Now)
            {
                error = "Reservations cannot be canceled after the game starts.";
                return false;
            }

            reservation.IsCanceled = true;
            listing.ReservedSpaces--;
            error = null;
            return true;
        }
    }

    public bool TryAddRating(Guid reservationId, int stars, out string? error)
    {
        lock (_sync)
        {
            var reservation = _reservations.SingleOrDefault(item => item.Id == reservationId);
            var listing = reservation is null ? null : _listings.SingleOrDefault(item => item.Id == reservation.ListingId);
            var game = listing is null ? null : _games.SingleOrDefault(item => item.Id == listing.HomeGameId);
            if (reservation is null || reservation.IsCanceled || listing is null || game is null)
            {
                error = "The reservation could not be found.";
                return false;
            }
            if (!game.IsCompleted)
            {
                error = "Ratings are available after the game is complete.";
                return false;
            }
            if (stars is < 1 or > 5)
            {
                error = "Choose a rating from 1 to 5 stars.";
                return false;
            }
            if (reservation.RatingSubmitted)
            {
                error = "This reservation has already been rated.";
                return false;
            }

            _ratings.Add(new Rating { ReservationId = reservationId, ListingId = listing.Id, Stars = stars });
            reservation.RatingSubmitted = true;
            error = null;
            return true;
        }
    }
}
