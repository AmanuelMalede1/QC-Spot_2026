# Data Model: Open Spots JSON Schema

No application entities change. The schema documents the existing serialized shape.

| JSON object | Source type | Properties (type, nullable?) |
|---|---|---|
| root | `OpenSpotsFeedResponse` | `spots`: array of spot |
| spot | `PublicSpotProjection` | `id` uuid · `address` string · `availableSpaces` integer ≥ 0 · `walkingDistance` number ≥ 0 · `walkingDistanceUnit` string · `distanceFrom` string · `pricePerSpot` number ≥ 0 · `game` game · `weather` weather or null · `averageRating` number 1–5 or null · `ratingCount` integer ≥ 0 |
| game | `HomeGame` | `id` uuid · `team` integer enum 0/1/2 · `opponent` string · `start` date-time · `stadium` string · `isActive` boolean · `source` string · `sourceGameId` string · `lastUpdated` date-time · `isStale` boolean · `isTimeTbd` boolean · `isCompleted` boolean · `displayTeam` string |
| weather | `WeatherForecast` | `homeGameId` uuid · `summary`, `temperatureUnit`, `shortForecast`, `precipitation`, `precipitationGuidance`: string or null · `temperature` integer or null · `forecastAsOfUtc` date-time or null · `isRetained`, `isUnavailable`, `isAvailable`: boolean |

All properties are required (they are always serialized, sometimes as `null`). `additionalProperties` is `false` on every object.
