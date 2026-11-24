namespace QC_Spot.Models;

public sealed class Reservation
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid ListingId { get; init; }
    public string FanName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string LicensePlate { get; init; } = string.Empty;
    public decimal PriceAtConfirmation { get; init; }
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.Now;
    public bool RatingSubmitted { get; set; }
    public bool IsCanceled { get; set; }
}
