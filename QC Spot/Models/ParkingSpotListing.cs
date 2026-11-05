namespace QC_Spot.Models;

public sealed class ParkingSpotListing
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string HomeownerName { get; init; } = string.Empty;
    public string Address { get; init; } = string.Empty;
    public int TotalSpaces { get; init; }
    public int ReservedSpaces { get; set; }
    public decimal WalkingDistance { get; init; }
    public Guid HomeGameId { get; init; }
    public decimal PricePerSpot { get; init; }
    public int AvailableSpaces => Math.Max(0, TotalSpaces - ReservedSpaces);
    public bool IsOpen => AvailableSpaces > 0;
}
