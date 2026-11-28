using Microsoft.EntityFrameworkCore;
using QC_Spot.Models;

namespace QC_Spot.Data;

public sealed class QcSpotDbContext(DbContextOptions<QcSpotDbContext> options) : DbContext(options)
{
    public DbSet<ScheduleSnapshot> ScheduleSnapshots => Set<ScheduleSnapshot>();
    public DbSet<ProviderRefreshState> ProviderRefreshStates => Set<ProviderRefreshState>();
    public DbSet<GameWeatherSnapshot> GameWeatherSnapshots => Set<GameWeatherSnapshot>();
    public DbSet<WeatherRefreshState> WeatherRefreshStates => Set<WeatherRefreshState>();
    public DbSet<NeighborhoodInsightSnapshot> NeighborhoodInsightSnapshots => Set<NeighborhoodInsightSnapshot>();
    public DbSet<NeighborhoodInsightRefreshState> NeighborhoodInsightRefreshStates => Set<NeighborhoodInsightRefreshState>();
    public DbSet<ParkingSpotListing> Listings => Set<ParkingSpotListing>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<Rating> Ratings => Set<Rating>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ScheduleSnapshot>(game =>
        {
            game.ToTable("ScheduleSnapshots");
            game.HasKey(item => item.Id);
            game.Property(item => item.Id).ValueGeneratedNever();
            game.Property(item => item.Source).IsRequired();
            game.Property(item => item.SourceGameId).IsRequired();
            game.Property(item => item.Opponent).IsRequired();
            game.Property(item => item.Stadium).IsRequired();
            game.HasIndex(item => new { item.Source, item.SourceGameId }).IsUnique();
            game.HasIndex(item => new { item.IsActive, item.Start });
        });

        modelBuilder.Entity<NeighborhoodInsightSnapshot>(snapshot =>
        {
            snapshot.ToTable("NeighborhoodInsightSnapshots");
            snapshot.HasKey(item => item.Id);
            snapshot.Property(item => item.Id).ValueGeneratedNever();
            snapshot.Property(item => item.Neighborhood).IsRequired();
            snapshot.Property(item => item.BusinessType).IsRequired();
            snapshot.Property(item => item.SafetyScore).HasPrecision(5, 2);
            snapshot.Property(item => item.GrowthScore).HasPrecision(5, 2);
            snapshot.Property(item => item.OverallScore).HasPrecision(5, 2);
            snapshot.HasIndex(item => item.Neighborhood);
            snapshot.HasIndex(item => new { item.OverallScore, item.Neighborhood });
        });

        modelBuilder.Entity<NeighborhoodInsightRefreshState>(state =>
        {
            state.ToTable("NeighborhoodInsightRefreshStates");
            state.HasKey(item => item.Provider);
            state.Property(item => item.Provider).ValueGeneratedNever();
        });

        modelBuilder.Entity<GameWeatherSnapshot>(weather =>
        {
            weather.ToTable("GameWeatherSnapshots");
            weather.HasKey(item => item.HomeGameId);
            weather.Property(item => item.HomeGameId).ValueGeneratedNever();
            weather.Property(item => item.TemperatureUnit).IsRequired();
            weather.Property(item => item.ShortForecast).IsRequired();
            weather.Property(item => item.PrecipitationGuidance).IsRequired();
            weather.HasIndex(item => item.ForecastStartUtc);
        });

        modelBuilder.Entity<WeatherRefreshState>(state =>
        {
            state.ToTable("WeatherRefreshStates");
            state.HasKey(item => item.Provider);
            state.Property(item => item.Provider).ValueGeneratedNever();
        });

        modelBuilder.Entity<ProviderRefreshState>(state =>
        {
            state.ToTable("ProviderRefreshStates");
            state.HasKey(item => item.Provider);
            state.Property(item => item.Provider).ValueGeneratedNever();
        });

        modelBuilder.Entity<ParkingSpotListing>(listing =>
        {
            listing.ToTable("Listings");
            listing.HasKey(item => item.Id);
            listing.Property(item => item.Id).ValueGeneratedNever();
            listing.Property(item => item.HomeownerName).IsRequired();
            listing.Property(item => item.Address).IsRequired();
            listing.Property(item => item.MatchedAddress).IsRequired(false);
            listing.Property(item => item.Latitude).IsRequired(false);
            listing.Property(item => item.Longitude).IsRequired(false);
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
