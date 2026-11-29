namespace QC_Spot.Models;

public sealed class ScheduleSnapshot
{
    public Guid Id { get; set; }
    public string Source { get; set; } = string.Empty;
    public string SourceGameId { get; set; } = string.Empty;
    public Team Team { get; set; }
    public string Opponent { get; set; } = string.Empty;
    public DateTimeOffset Start { get; set; }
    public string Stadium { get; set; } = string.Empty;
    public bool IsHome { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset LastUpdated { get; set; }
    public bool IsCanceled { get; set; }
    public bool IsTimeTbd { get; set; }
}
