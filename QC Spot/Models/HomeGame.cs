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
    public Team Team { get; init; }
    public DateTimeOffset Start { get; set; }
    public string Stadium { get; init; } = "Paycor Stadium";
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
