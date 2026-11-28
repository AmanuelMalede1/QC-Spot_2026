namespace QC_Spot.Models;

public sealed class NeighborhoodInsightSnapshot
{
    public int Id { get; set; }
    public string Neighborhood { get; set; } = string.Empty;
    public string BusinessType { get; set; } = string.Empty;
    public int ReportedCrimes { get; set; }
    public int BuildingPermits { get; set; }
    public decimal SafetyScore { get; set; }
    public decimal GrowthScore { get; set; }
    public decimal OverallScore { get; set; }
    public DateTimeOffset SavedAtUtc { get; set; }
    public DateTimeOffset SnapshotUpdatedAtUtc { get; set; }
}
