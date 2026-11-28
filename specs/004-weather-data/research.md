# Research: Game-Time Weather Data

## Decision 1: Use the National Weather Service hourly forecast endpoint

- **Decision**: Use `https://api.weather.gov/gridpoints/ILN/35,38/forecast/hourly` as the sole weather source for the three Cincinnati venues.
- **Rationale**: The specified grid point covers the target stadium area and returns the required `properties.periods[]` hourly structure.
- **Alternatives considered**: Per-stadium weather endpoints were rejected because the feature specifies one downtown Cincinnati grid point and they would add unnecessary external calls.

## Decision 2: Send a configured User-Agent on every request

- **Decision**: Configure an application name and contact value and construct a non-empty `User-Agent` header for every weather.gov request.
- **Rationale**: The provider requires client identification; configuration keeps deployment-specific contact information out of source code.
- **Alternatives considered**: A hard-coded generic User-Agent was rejected because it is not suitable for operations or deployment-specific contact information.

## Decision 3: Refresh weather in the background and read synchronously from snapshots

- **Decision**: Add a hosted background refresh worker that fetches and parses weather data, updates an in-process catalog, and persists successful normalized snapshots to Azure SQL. Keep `IWeatherForecastProvider.GetForecast(Guid)` synchronous and unchanged.
- **Rationale**: Page requests must never wait on weather.gov. The existing schedule feature already establishes the background refresh and persisted snapshot pattern.
- **Alternatives considered**: Fetching weather during each page request was rejected because it violates the latency and availability requirements. In-memory-only weather was rejected because successful data must survive restarts when Azure SQL is configured.

## Decision 4: Match periods by UTC containment

- **Decision**: Normalize both the game's start and provider period boundaries to UTC and select the first valid period satisfying `period.startTime <= game.Start < period.endTime`.
- **Rationale**: Containment handles seconds, offsets, daylight-saving transitions, and exact end-boundary behavior without relying on local clock text.
- **Alternatives considered**: Matching only by formatted local hour was rejected because it can select the wrong period across offsets or boundaries. Nearest-period selection was rejected because the specification requires no forecast when no period contains the instant.

## Decision 5: Retain the last successful weather snapshot on failure

- **Decision**: Treat HTTP errors, timeouts, cancellation, invalid JSON, missing required response data, and invalid periods as failed refreshes; leave the last successful normalized weather snapshot unchanged. A valid response with zero valid periods replaces the provider snapshot with an empty snapshot.
- **Rationale**: Visitors retain useful weather information during temporary provider outages while invalid data is not presented as current.
- **Alternatives considered**: Clearing all weather on any failure was rejected because it creates avoidable user-visible gaps. Displaying seeded weather was rejected by clarification because seeded values must never be shown.

## Decision 6: Use normalized weather records associated with HomeGame.Id

- **Decision**: Persist one normalized weather snapshot per game identity, with selected temperature, unit, short forecast, precipitation probability, guidance text, and retrieval timestamps.
- **Rationale**: Both game cards and parking spot cards already resolve the same normalized `HomeGame.Id`, so a shared record prevents inconsistent projections and preserves listing identity.
- **Alternatives considered**: Recomputing weather separately for each card was rejected because it duplicates work and risks inconsistent results.

## Decision 7: Apply bounded refresh behavior

- **Decision**: Use cancellation-aware HTTP requests, the existing application background-worker pattern, a finite request timeout, and a bounded refresh interval. The exact configured interval and timeout will follow the schedule refresh conventions unless the deployment configuration overrides them.
- **Rationale**: Bounded work protects the hosted application and satisfies the constitution's performance and cancellation requirements.
- **Alternatives considered**: Unbounded retries or page-triggered retries were rejected because they can delay shutdown and page requests.
