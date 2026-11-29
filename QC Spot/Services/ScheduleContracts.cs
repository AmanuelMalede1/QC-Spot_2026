using QC_Spot.Models;

namespace QC_Spot.Services;

public static class ScheduleProviders
{
    public const string Reds = "mlb-reds";
    public const string Bengals = "espn-bengals";
    public const string FcCincinnati = "espn-fc-cincinnati";
}

public sealed record ExternalGame(
    string Provider,
    string SourceGameId,
    Team Team,
    string Opponent,
    DateTimeOffset Start,
    string Stadium,
    bool IsHome,
    bool IsCanceled = false,
    // True when the provider has the date but not the kickoff time yet; Start then holds a placeholder time.
    bool IsTimeTbd = false);

public interface IScheduleProviderClient
{
    string Provider { get; }
    Task<IReadOnlyList<ExternalGame>> GetGamesAsync(DateTimeOffset now, CancellationToken cancellationToken);
}

public interface IHomeGameSnapshotUpdater
{
    Task RefreshAsync(CancellationToken cancellationToken);
}
