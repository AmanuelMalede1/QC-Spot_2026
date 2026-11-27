# Schedule Feed and Catalog Contracts

## Provider inputs

### MLB Reds

- Request: `GET https://statsapi.mlb.com/api/v1/schedule`
- Query: `sportId=1`, `teamId=113`, `startDate={current date}`, `endDate={current date + 60 calendar days}`, `gameType=R`.
- Read games from `dates[].games[]`.
- Source key: `gamePk`.
- Start: `gameDate`.
- Venue: `venue.name`; accept only exact `Great American Ball Park`.
- Team: `Reds`.
- Opponent: the participating team other than Cincinnati.

### ESPN Bengals

- Request: `GET https://site.api.espn.com/apis/site/v2/sports/football/nfl/teams/cin/schedule`.
- Read events from `events[]`.
- Source key: `id`.
- Start: `date`.
- Venue: `competitions[].venue.fullName`.
- Home rule: accept only the competition where Cincinnati's competitor has `homeAway: "home"`.
- Team: `Bengals`.

### ESPN FC Cincinnati

- Request: `GET https://site.api.espn.com/apis/site/v2/sports/soccer/usa.1/teams/18267/schedule`.
- Read events from `events[]`.
- Source key: `id`.
- Start: `date`.
- Venue: `competitions[].venue.fullName`.
- Home rule: accept only the competition where Cincinnati's competitor has `homeAway: "home"`.
- Team: `FcCincinnati`.

## Normalized catalog contract

The existing interface remains unchanged:

```csharp
public interface IHomeGameCatalog
{
	IReadOnlyList<HomeGame> GetGames();
	WeatherForecast? GetForecast(Guid gameId);
}
```

The catalog implementation must:

- return only normalized records known to the catalog;
- preserve stable IDs for the same provider and source key;
- return persisted last-successful records when a provider's latest refresh fails;
- avoid performing HTTP calls from `GetGames()` or `GetForecast()`;
- be safe for concurrent reads from Razor Pages while a background refresh updates the snapshot;
- retain records needed to resolve existing parking listings even when they are no longer active/upcoming.

## Refresh contract

The background refresh component owns provider calls and accepts a cancellation token. It must:

- execute providers independently and bound each request by timeout/cancellation;
- persist a successful provider snapshot atomically;
- leave the previous snapshot unchanged on provider failure or invalid response;
- log structured provider/failure information without credentials or raw sensitive payloads;
- never be invoked by a page handler as part of rendering.

## Page contract

The home page reads `IHomeGameCatalog` through the existing marketplace flow. It displays each upcoming game with:

- team;
- opponent;
- Eastern Time date and time;
- stadium.

If no current or retained upcoming games exist, the page displays its established empty state without provider diagnostics or stack traces.
