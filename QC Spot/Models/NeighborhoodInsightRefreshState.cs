namespace QC_Spot.Models;

public sealed class NeighborhoodInsightRefreshState
{
    public string Provider { get; set; } = string.Empty;
    public DateTimeOffset? LastAttemptedUtc { get; set; }
    public DateTimeOffset? LastSuccessfulUtc { get; set; }
    public string? LastErrorCategory { get; set; }
    public DateTimeOffset? SnapshotUpdatedAtUtc { get; set; }
}
