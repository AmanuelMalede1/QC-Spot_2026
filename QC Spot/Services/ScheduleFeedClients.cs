using System.Globalization;
using System.Text.Json;
using QC_Spot.Models;

namespace QC_Spot.Services;

public sealed class MlbRedsScheduleClient(HttpClient httpClient, ILogger<MlbRedsScheduleClient> logger) : IScheduleProviderClient
{
    public string Provider => ScheduleProviders.Reds;

    public async Task<IReadOnlyList<ExternalGame>> GetGamesAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        var today = ScheduleTime.ToEastern(now).Date;
        var startDate = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var endDate = today.AddDays(60).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var url = $"https://statsapi.mlb.com/api/v1/schedule?sportId=1&teamId=113&startDate={startDate}&endDate={endDate}&gameType=R";
        using var response = await httpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        // FR-012: a response without a "dates" array does not match the schema. Throwing keeps the previous
        // snapshot; only a valid response with an empty array replaces it.
        var dates = ScheduleFeed.RequireArray(document.RootElement, "dates");
        var games = new List<ExternalGame>();

        foreach (var date in dates.EnumerateArray())
        {
            if (!date.TryGetProperty("games", out var dateGames)) continue;
            foreach (var game in dateGames.EnumerateArray())
            {
                try
                {
                    var id = game.GetProperty("gamePk").ToString();
                    var start = game.GetProperty("gameDate").GetDateTimeOffset();
                    var venue = game.TryGetProperty("venue", out var venueElement) &&
                        venueElement.TryGetProperty("name", out var venueNameElement)
                        ? venueNameElement.GetString()
                        : KnownHomeVenue(Team.Reds);
                    var teams = game.GetProperty("teams");
                    var home = teams.GetProperty("home").GetProperty("team").GetProperty("name").GetString();
                    var away = teams.GetProperty("away").GetProperty("team").GetProperty("name").GetString();
                    if (venue is null ||
                        string.IsNullOrWhiteSpace(venue) ||
                        !string.Equals(venue, KnownHomeVenue(Team.Reds), StringComparison.Ordinal) ||
                        string.IsNullOrWhiteSpace(home) || string.IsNullOrWhiteSpace(away) ||
                        !string.Equals(home, "Cincinnati Reds", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    var timeTbd = game.TryGetProperty("status", out var status) && status.ValueKind == JsonValueKind.Object &&
                        status.TryGetProperty("startTimeTBD", out var tbd) && tbd.ValueKind == JsonValueKind.True;
                    games.Add(new ExternalGame(Provider, id, Team.Reds, away, start, venue, true, IsCanceledOrPostponed(game), timeTbd));
                }
                catch (Exception ex) when (ex is KeyNotFoundException or InvalidOperationException or FormatException or JsonException)
                {
                    logger.LogWarning("Skipping malformed Reds schedule record ({ErrorType})", ex.GetType().Name);
                }
            }
        }

        return ScheduleFeed.Deduplicate(games);
    }

    // MLB keeps a postponed game's gamePk and lists it again on its new date. The postponed entry is
    // marked inactive; the rescheduled entry wins during deduplication (FR-018).
    private static bool IsCanceledOrPostponed(JsonElement game)
    {
        if (!game.TryGetProperty("status", out var status) || status.ValueKind != JsonValueKind.Object)
            return false;
        var coded = status.TryGetProperty("codedGameState", out var codedElement) ? codedElement.GetString() : null;
        var detailed = status.TryGetProperty("detailedState", out var detailedElement) ? detailedElement.GetString() : null;
        return coded is "C" or "D" ||
            ScheduleFeed.ContainsAny(detailed, "Postponed", "Cancelled", "Canceled");
    }

    private static string? KnownHomeVenue(Team team) => team switch
    {
        Team.Reds => "Great American Ball Park",
        Team.Bengals => "Paycor Stadium",
        Team.FcCincinnati => "TQL Stadium",
        _ => null
    };
}

public sealed class EspnScheduleClient(HttpClient httpClient, string provider, Team team, ILogger<EspnScheduleClient> logger) : IScheduleProviderClient
{
    public string Provider => provider;

    public async Task<IReadOnlyList<ExternalGame>> GetGamesAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync(string.Empty, cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        // FR-012: a response without an "events" array is schema-invalid and must not replace the snapshot.
        var events = ScheduleFeed.RequireArray(document.RootElement, "events");
        var games = new List<ExternalGame>();

        foreach (var item in events.EnumerateArray())
        {
            try
            {
                var id = item.GetProperty("id").GetString();
                var start = item.GetProperty("date").GetDateTimeOffset();
                var competition = item.GetProperty("competitions").EnumerateArray().FirstOrDefault();
                var competitors = competition.GetProperty("competitors");
                if (competitors.GetArrayLength() != 2) continue;
                JsonElement? local = null;
                JsonElement? opponent = null;
                foreach (var competitor in competitors.EnumerateArray())
                {
                    var homeAway = competitor.GetProperty("homeAway").GetString();
                    var displayName = competitor.GetProperty("team").GetProperty("displayName").GetString();
                    if (homeAway == "home" && IsExpectedTeam(displayName)) local = competitor;
                    else if (!IsExpectedTeam(displayName)) opponent = competitor;
                }
                if (local is null || opponent is null) continue;
                var venue = competition.GetProperty("venue").GetProperty("fullName").GetString();
                var opponentName = opponent.Value.GetProperty("team").GetProperty("displayName").GetString();
                if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(venue) || string.IsNullOrWhiteSpace(opponentName)) continue;
                var canceled = IsCanceledOrPostponed(competition) || IsCanceledOrPostponed(item);
                // ESPN sends "timeValid": false (and a 05:00 UTC placeholder, midnight ET) until kickoff is announced.
                var timeTbd = competition.TryGetProperty("timeValid", out var timeValid) && timeValid.ValueKind == JsonValueKind.False;
                games.Add(new ExternalGame(Provider, id, team, opponentName, start, venue, true, canceled, timeTbd));
            }
            catch (Exception ex) when (ex is KeyNotFoundException or InvalidOperationException or FormatException or JsonException)
            {
                logger.LogWarning("Skipping malformed ESPN schedule record for {Provider} ({ErrorType})", Provider, ex.GetType().Name);
            }
        }
        return ScheduleFeed.Deduplicate(games);
    }

    // ESPN reports e.g. STATUS_CANCELED or STATUS_POSTPONED under status.type.name.
    private static bool IsCanceledOrPostponed(JsonElement element) =>
        element.ValueKind == JsonValueKind.Object &&
        element.TryGetProperty("status", out var status) && status.ValueKind == JsonValueKind.Object &&
        status.TryGetProperty("type", out var type) && type.ValueKind == JsonValueKind.Object &&
        type.TryGetProperty("name", out var name) && name.ValueKind == JsonValueKind.String &&
        ScheduleFeed.ContainsAny(name.GetString(), "CANCEL", "POSTPONED");

    private bool IsExpectedTeam(string? name) => team switch
    {
        Team.Bengals => name?.Contains("Bengals", StringComparison.OrdinalIgnoreCase) == true,
        Team.FcCincinnati => name?.Contains("FC Cincinnati", StringComparison.OrdinalIgnoreCase) == true,
        _ => false
    };
}

internal static class ScheduleFeed
{
    public static JsonElement RequireArray(JsonElement root, string property)
    {
        if (root.ValueKind != JsonValueKind.Object ||
            !root.TryGetProperty(property, out var value) ||
            value.ValueKind != JsonValueKind.Array)
        {
            throw new JsonException($"Schedule response is missing the '{property}' array.");
        }
        return value;
    }

    // FR-016: one record per provider event ID. A scheduled entry beats a canceled/postponed one,
    // so a rescheduled game keeps its new start time.
    public static IReadOnlyList<ExternalGame> Deduplicate(IEnumerable<ExternalGame> games) => games
        .GroupBy(item => item.SourceGameId, StringComparer.Ordinal)
        .Select(group => group.FirstOrDefault(item => !item.IsCanceled) ?? group.First())
        .ToList();

    public static bool ContainsAny(string? value, params string[] terms) =>
        value is not null && terms.Any(term => value.Contains(term, StringComparison.OrdinalIgnoreCase));
}

public static class ScheduleTime
{
    public static readonly string EasternId = OperatingSystem.IsWindows() ? "Eastern Standard Time" : "America/New_York";

    public static DateTimeOffset ToEastern(DateTimeOffset value) =>
        TimeZoneInfo.ConvertTimeBySystemTimeZoneId(value, EasternId);

    // FR-023: "Sat, Apr 4 · 7:10 PM ET" in Eastern Time (daylight saving applied), culture-independent.
    public static string FormatEastern(DateTimeOffset value) =>
        ToEastern(value).ToString("ddd, MMM d · h:mm tt", CultureInfo.InvariantCulture) + " ET";

    // A game whose kickoff isn't announced shows its date with "Time TBD" instead of a placeholder time.
    public static string FormatGameStart(HomeGame game) => game.IsTimeTbd
        ? ToEastern(game.Start).ToString("ddd, MMM d", CultureInfo.InvariantCulture) + " · Time TBD"
        : FormatEastern(game.Start);

    public static string FormatEasternDate(DateTimeOffset value) =>
        ToEastern(value).ToString("MMM d", CultureInfo.InvariantCulture) + " ET";

    // The <time datetime> value: the Eastern date when kickoff is TBD, otherwise UTC to the second.
    // HTML allows at most three fraction digits, so the round-trip "o" format (seven) fails the W3C validator.
    public static string MachineReadableStart(HomeGame game) => game.IsTimeTbd
        ? ToEastern(game.Start).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        : game.Start.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
}
