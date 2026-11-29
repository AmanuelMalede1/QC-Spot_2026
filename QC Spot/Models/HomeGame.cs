namespace QC_Spot.Models;

public enum Team
{
    Bengals,
    Reds,
    FcCincinnati
}

public sealed class HomeGame
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Team Team { get; set; }
    public string Opponent { get; set; } = string.Empty;
    public DateTimeOffset Start { get; set; }
    public string Stadium { get; set; } = "Paycor Stadium";
    public bool IsActive { get; set; } = true;
    public string Source { get; set; } = "legacy";
    public string SourceGameId { get; set; } = string.Empty;
    public DateTimeOffset LastUpdated { get; set; } = DateTimeOffset.UtcNow;
    public bool IsStale { get; set; }
    // The date is set but the kickoff time isn't announced yet, so Start's time of day is a placeholder.
    public bool IsTimeTbd { get; set; }
    public bool IsCompleted => Start <= DateTimeOffset.Now;
    public string DisplayTeam => Team.DisplayName();
}

public static class TeamExtensions
{
    // Single source of truth for how each team is shown to fans.
    public static string DisplayName(this Team team) => team switch
    {
        Team.FcCincinnati => "FC Cincinnati",
        _ => team.ToString()
    };
}
