# Data Model: Game-Time Weather Data

## HourlyForecastPeriod

Provider-facing normalized candidate period.

| Field | Type | Constraints |
|---|---|---|
| Start | DateTimeOffset | Required; persisted/comparison value normalized to UTC |
| End | DateTimeOffset | Required; must be greater than Start |
| Temperature | int | Required |
| TemperatureUnit | string | Required; provider value is displayed without implicit conversion |
| ProbabilityOfPrecipitation | int | Required; expected range 0–100 |
| ShortForecast | string | Required |

Invalid periods are ignored. A period is eligible for a game only when `Start <= HomeGame.Start < End` using UTC instants.

## GameWeatherForecast

Normalized successful weather snapshot associated with one existing game.

| Field | Type | Constraints |
|---|---|---|
| HomeGameId | Guid | Required; foreign-key-compatible with normalized game identity; unique |
| ForecastStart | DateTimeOffset | Required; UTC |
| ForecastEnd | DateTimeOffset | Required; UTC |
| Temperature | int | Required |
| TemperatureUnit | string | Required |
| ProbabilityOfPrecipitation | int | Required |
| ShortForecast | string | Required |
| PrecipitationGuidance | string | Required; one of the two specified visitor messages |
| LastUpdatedUtc | DateTimeOffset | Required |
| IsAvailable | bool | True for a valid matching forecast |

A no-match result is represented by the absence of an available record for the game, not by seeded values. The read model returns the forecast-horizon message to the presentation layer when no available record exists.

## WeatherRefreshState

Provider-level refresh metadata.

| Field | Type | Constraints |
|---|---|---|
| Provider | string | Primary key; fixed weather.gov provider key |
| LastAttemptedUtc | DateTimeOffset? | Updated for each background attempt |
| LastSuccessfulUtc | DateTimeOffset? | Updated only after a valid response is persisted |
| LastErrorCategory | string? | Safe category only; never raw payload, URL, credentials, or stack trace |

## Relationships and lifecycle

- `GameWeatherForecast.HomeGameId` maps to the existing normalized `HomeGame.Id`.
- A successful weather refresh replaces the current weather snapshot atomically for the provider's response.
- A failed refresh leaves prior successful records unchanged.
- A valid response with no valid periods clears/replaces current available weather records with an empty successful snapshot; cards then show the forecast-horizon message.
- Weather records are never allowed to alter `HomeGame.Id` or `ParkingSpotListing.HomeGameId`.
- On application restart, Azure SQL snapshots are loaded into the in-process weather read model before synchronous page reads.
