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
    public string DisplayTeam => Team switch
    {
        Team.FcCincinnati => "FC Cincinnati",
        _ => Team.ToString()
    };
}
