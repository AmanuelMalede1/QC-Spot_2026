using Microsoft.EntityFrameworkCore;
using QC_Spot.Data;
using QC_Spot.Models;

namespace QC_Spot.Services;

// Database-backed store with the same rules as InMemoryQcSpotStore. Each call uses its own
// short-lived DbContext, so this store is safe to register as a singleton.
public sealed class SqlQcSpotStore(
    IDbContextFactory<QcSpotDbContext> contextFactory,
    IHomeGameCatalog catalog,
    ILogger<SqlQcSpotStore> logger) : IQcSpotStore
{
    private const int MaxSaveAttempts = 3;

    public IReadOnlyList<HomeGame> Games => catalog.GetGames();

    public IReadOnlyList<ParkingSpotListing> Listings => Read(db => db.Listings.AsNoTracking().ToList());
    public IReadOnlyList<Reservation> Reservations => Read(db => db.Reservations.AsNoTracking().ToList());
    public IReadOnlyList<Rating> Ratings => Read(db => db.Ratings.AsNoTracking().ToList());

    public void AddListing(ParkingSpotListing listing)
    {
        using var db = contextFactory.CreateDbContext();
        db.Listings.Add(listing);
        db.SaveChanges();
    }

    public bool TryReserve(Guid listingId, string fanName, string email, string licensePlate, out Reservation? reservation)
    {
        for (var attempt = 1; attempt <= MaxSaveAttempts; attempt++)
        {
            using var db = contextFactory.CreateDbContext();
            var listing = db.Listings.SingleOrDefault(item => item.Id == listingId);
            var game = listing is null ? null : FindGame(listing.HomeGameId);
            if (listing is null || game is null || game.IsCompleted || !listing.IsOpen)
            {
                reservation = null;
                return false;
            }

            listing.ReservedSpaces++;
            var created = new Reservation
            {
                ListingId = listingId,
                FanName = fanName.Trim(),
                Email = email.Trim(),
                LicensePlate = licensePlate.Trim(),
                PriceAtConfirmation = listing.PricePerSpot
            };
            db.Reservations.Add(created);

            if (TrySave(db))
            {
                reservation = created;
                return true;
            }
        }

        reservation = null;
        return false;
    }

    public bool TryCancel(Guid reservationId, string email, out string? error)
    {
        for (var attempt = 1; attempt <= MaxSaveAttempts; attempt++)
        {
            using var db = contextFactory.CreateDbContext();
            var reservation = db.Reservations.SingleOrDefault(item => item.Id == reservationId);
            if (reservation is null || reservation.IsCanceled ||
                string.IsNullOrWhiteSpace(email) ||
                !string.Equals(reservation.Email, email.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                error = "We couldn't find an active reservation matching those details.";
                return false;
            }

            var listing = db.Listings.SingleOrDefault(item => item.Id == reservation.ListingId);
            var game = listing is null ? null : FindGame(listing.HomeGameId);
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

            if (TrySave(db))
            {
                error = null;
                return true;
            }
        }

        error = "This reservation could not be canceled right now. Please try again.";
        return false;
    }

    public bool TryAddRating(Guid reservationId, int stars, out string? error)
    {
        using var db = contextFactory.CreateDbContext();
        var reservation = db.Reservations.SingleOrDefault(item => item.Id == reservationId);
        var listing = reservation is null ? null : db.Listings.AsNoTracking().SingleOrDefault(item => item.Id == reservation.ListingId);
        var game = listing is null ? null : FindGame(listing.HomeGameId);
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

        db.Ratings.Add(new Rating { ReservationId = reservationId, ListingId = listing.Id, Stars = stars });
        reservation.RatingSubmitted = true;
        try
        {
            db.SaveChanges();
        }
        catch (DbUpdateException ex)
        {
            // The unique index on ReservationId rejects a second rating submitted at the same time.
            // Only say "already rated" when a rating really exists; anything else is a different failure.
            if (RatingExists(reservationId))
            {
                error = "This reservation has already been rated.";
                return false;
            }

            logger.LogError(ex, "Saving a rating for reservation {ReservationId} failed", reservationId);
            error = "Your rating couldn't be saved right now. Please try again.";
            return false;
        }

        error = null;
        return true;
    }

    private HomeGame? FindGame(Guid gameId) => catalog.GetGames().SingleOrDefault(item => item.Id == gameId);

    private bool RatingExists(Guid reservationId)
    {
        try
        {
            return Read(db => db.Ratings.AsNoTracking().Any(item => item.ReservationId == reservationId));
        }
        catch (Exception)
        {
            // The database is unreachable too; let the caller report a general failure.
            return false;
        }
    }

    private T Read<T>(Func<QcSpotDbContext, T> query)
    {
        using var db = contextFactory.CreateDbContext();
        return query(db);
    }

    // False when another request changed the same listing first; the caller reloads and retries.
    private static bool TrySave(QcSpotDbContext db)
    {
        try
        {
            db.SaveChanges();
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }
}
