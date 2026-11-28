namespace QC_Spot.Models;

public sealed class WeatherRefreshState
{
    public string Provider { get; set; } = string.Empty;
    public DateTimeOffset? LastAttemptedUtc { get; set; }
    public DateTimeOffset? LastSuccessfulUtc { get; set; }
    public string? LastErrorCategory { get; set; }
}
