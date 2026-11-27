using Microsoft.EntityFrameworkCore;
using QC_Spot.Models;

namespace QC_Spot.Data;

// Listings, reservations, and ratings live in the database. Home games stay in the
// seeded catalog (with stable IDs) so their weather and start times keep working.
public sealed class QcSpotDbContext(DbContextOptions<QcSpotDbContext> options) : DbContext(options)
{
    public DbSet<ParkingSpotListing> Listings => Set<ParkingSpotListing>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<Rating> Ratings => Set<Rating>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ParkingSpotListing>(listing =>
        {
            listing.ToTable("Listings");
            listing.HasKey(item => item.Id);
            listing.Property(item => item.Id).ValueGeneratedNever();
            listing.Property(item => item.HomeownerName).IsRequired();
            listing.Property(item => item.Address).IsRequired();
            listing.Property(item => item.WalkingDistance).HasPrecision(6, 2);
            listing.Property(item => item.PricePerSpot).HasPrecision(10, 2);
            // Two fans reserving the last spot at once: only one save wins.
            listing.Property(item => item.ReservedSpaces).IsConcurrencyToken();
            listing.HasIndex(item => item.HomeGameId);
        });

        modelBuilder.Entity<Reservation>(reservation =>
        {
            reservation.ToTable("Reservations");
            reservation.HasKey(item => item.Id);
            reservation.Property(item => item.Id).ValueGeneratedNever();
            reservation.Property(item => item.FanName).IsRequired();
            reservation.Property(item => item.Email).IsRequired();
            reservation.Property(item => item.LicensePlate).IsRequired();
            reservation.Property(item => item.PriceAtConfirmation).HasPrecision(10, 2);
            reservation.HasOne<ParkingSpotListing>()
                .WithMany()
                .HasForeignKey(item => item.ListingId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<Rating>(rating =>
        {
            rating.ToTable("Ratings");
            rating.HasKey(item => item.Id);
            rating.Property(item => item.Id).ValueGeneratedNever();
            // One rating per reservation, enforced by the database too.
            rating.HasIndex(item => item.ReservationId).IsUnique();
            rating.HasIndex(item => item.ListingId);
            rating.HasOne<Reservation>()
                .WithMany()
                .HasForeignKey(item => item.ReservationId)
                .OnDelete(DeleteBehavior.NoAction);
            rating.HasOne<ParkingSpotListing>()
                .WithMany()
                .HasForeignKey(item => item.ListingId)
                .OnDelete(DeleteBehavior.NoAction);
        });
    }
}
