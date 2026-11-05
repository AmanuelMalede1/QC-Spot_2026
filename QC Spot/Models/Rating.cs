namespace QC_Spot.Models;

public sealed class Rating
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid ReservationId { get; init; }
    public Guid ListingId { get; init; }
    public int Stars { get; init; }
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.Now;
}
