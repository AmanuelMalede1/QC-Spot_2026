# Feature Specification: Game-Time Weather Data

**Feature Branch**: `Weather-Data-maledeat`
**Created**: 2026-11-27
**Status**: Draft
**Input**: User description: "Integrate the weather.gov hourly forecast for downtown Cincinnati and show the forecast for each game's start time on game and parking spot cards."

## Clarifications

### Session 2026-11-27

- Q: How should weather forecasts be refreshed and persisted? → A: Use background refresh with Azure SQL snapshots; page requests read persisted/in-process snapshots and do not call weather.gov.
- Q: How should a game start be matched to a forecast period? → A: Select the hourly period containing the game start as a UTC instant: `period startTime <= game start < endTime`; if none matches, show no forecast.
- Q: What User-Agent should weather.gov requests use? → A: Use a configured application name and contact value on every request.
- Q: When weather.gov fails after a successful weather refresh, what should cards show? → A: Retain the last successful forecast and label it `Forecast as of <time> ET`. If the retained forecast is older than 12 hours, show `Forecast unavailable` instead of the old values.
- Q: Should seeded weather be removed after implementation? → A: Yes; seeded weather values must never be displayed.

## User Scenarios & Testing

### User Story 1 - View game-time weather (Priority: P1)

As a visitor, I want to see the weather forecast for the hour a game starts so that I can prepare for attending the game and parking nearby.

**Why this priority**: Game-time conditions are the primary user value of this feature.

**Independent Test**: Provide a deterministic weather.gov response and a game start time, then verify the matching hourly period is projected on the game card and its parking spot cards.

**Acceptance Scenarios**:

1. **Given** a game starts during an available hourly forecast period, **When** the home page loads, **Then** the game card shows the period's temperature, temperature unit, short forecast, and precipitation guidance.
2. **Given** a parking spot belongs to a game with an available hourly forecast, **When** the home page loads, **Then** the parking spot card shows the same game-time weather details and precipitation guidance.
3. **Given** the hourly period's probability of precipitation is greater than 20, **When** the forecast is displayed, **Then** the application shows `Bring rain gear for the game`.
4. **Given** the hourly period's probability of precipitation is less than or equal to 20, **When** the forecast is displayed, **Then** the application shows `No rain expected at game time`.
5. **Given** weather.gov fails after a successful refresh, **When** the retained forecast is no more than 12 hours old, **Then** the card shows the retained values with `Forecast as of <time> ET`; **when** it is older than 12 hours, **Then** the card shows `Forecast unavailable` instead of the old values.

---

### User Story 2 - Handle forecast horizon (Priority: P1)

As a visitor, I want a clear message when the weather service does not yet forecast my game date so that missing data is not mistaken for a clear forecast.

**Why this priority**: The source forecast covers approximately seven days and many scheduled games occur farther out.

**Independent Test**: Provide a game outside the available forecast periods and verify the cards show the closer-to-game-day message without seeded weather values.

**Acceptance Scenarios**:

1. **Given** no hourly period contains the game's start instant, **When** the game or parking spot card loads, **Then** it shows `Forecast available closer to game day`.
2. **Given** the weather source returns an empty or unavailable forecast, **When** the page loads, **Then** the page remains usable, retains the last successful forecast when one exists, and shows the closer-to-game-day message only for games without a retained or matching forecast.
3. **Given** a retained forecast no longer contains the game's current start time after rescheduling, **When** the page loads after a failed refresh, **Then** the application shows `Forecast available closer to game day` rather than displaying the retained values.

---

### User Story 3 - Respect weather.gov access and resilience (Priority: P1)

As an operator, I want weather.gov requests to follow the service requirements and fail safely so that the application remains reliable and the provider can identify the client.

**Why this priority**: The required User-Agent header and resilient behavior are necessary for a dependable external integration.

**Independent Test**: Inspect a deterministic HTTP request and simulate an unavailable or malformed response, then verify the request header and safe fallback behavior.

**Acceptance Scenarios**:

1. **Given** the application requests the hourly forecast, **When** the request is sent, **Then** it includes a non-empty configured application-name-and-contact `User-Agent` header.
2. **Given** weather.gov is unavailable, times out, or returns malformed data, **When** the page loads, **Then** existing game and parking data remains available, the last successful weather snapshot remains available, and no provider diagnostics are shown to visitors.
3. **Given** a valid weather response contains multiple periods, **When** a game's start time is projected, **Then** the period satisfying `startTime <= game start < endTime` using UTC instants is selected.

---

### Edge Cases

- A game's start time falls exactly on an hourly period start boundary and selects that period.
- A game's start time falls exactly on an hourly period end boundary and selects the next containing period, if present; it never selects the ended period.
- A game's start time has seconds or a non-zero offset; matching compares normalized UTC instants rather than local clock text.
- The forecast period uses a different temperature unit, which must be displayed with the provider's `temperatureUnit` rather than converted implicitly.
- `probabilityOfPrecipitation` or its `value` is missing; the forecast period is invalid and the application continues searching for another containing valid period before showing no forecast.
- `shortForecast`, temperature, start time, or end time is missing or invalid; the malformed period is ignored without invalidating other periods.
- Duplicate forecast periods exist; the first valid containing period in provider order is used deterministically.
- The hourly response has no `properties.periods` array, an empty array, invalid JSON, an HTTP failure, or a timeout; affected cards show the forecast-horizon message unless a retained successful snapshot exists.
- The weather request must include the configured application name and contact on every attempt.
- Weather provider failure must not trigger provider calls during every page request; retrieval occurs in the background refresh path.
- A game has no matching weather data because it is beyond the available forecast horizon; its existing game and parking data still render with `Forecast available closer to game day`.
- Seeded weather values are never used or displayed, including before the first successful weather refresh.
- A successful refresh recalculates forecasts for all active upcoming games using each game's current start time; rescheduled games are re-matched automatically.
- Forecasts for inactive, canceled, or already-started games are not displayed and may be deleted because weather rows are derived data and are never referenced by parking listings.
- If a successful refresh has no period containing a game's current start, that game's previous forecast is removed and the card shows `Forecast available closer to game day`.
- A retained forecast after a failed refresh is displayed only when its saved period still contains the game's current start time and it is no more than 12 hours old; otherwise the card shows the applicable fallback message.
- Cancellation during shutdown or refresh interruption stops the in-flight request without retrying, discards partial results, leaves the last successful snapshot unchanged, and allows the hosted worker to exit cleanly without an error log.

## Requirements

### Functional Requirements

- **FR-001**: The system MUST request the hourly forecast from `https://api.weather.gov/gridpoints/ILN/35,38/forecast/hourly`.
- **FR-002**: Every weather.gov request MUST include a non-empty configured application name and contact in the `User-Agent` header.
- **FR-003**: The system MUST parse forecast periods from `properties.periods[]`.
- **FR-004**: The system MUST read each candidate period's `startTime`, `endTime`, `temperature`, `temperatureUnit`, `probabilityOfPrecipitation.value`, and `shortForecast`.
- **FR-005**: The system MUST select the first valid provider period satisfying `startTime <= game start < endTime` when all instants are compared in UTC.
- **FR-006**: The system MUST show temperature, temperature unit, and short forecast on each game card when a matching valid forecast exists.
- **FR-007**: The system MUST show the same matching weather details on each parking spot card associated with the game.
- **FR-008**: When precipitation probability is greater than 20, the system MUST show `Bring rain gear for the game`.
- **FR-009**: When precipitation probability is less than or equal to 20, the system MUST show `No rain expected at game time`.
- **FR-010**: When no valid period contains the game start instant, the system MUST show `Forecast available closer to game day`.
- **FR-011**: Weather-provider failure, timeout, empty data, invalid JSON, and missing required fields MUST leave game and parking content usable; retained successful forecasts remain available and games without a forecast show the forecast-horizon message.
- **FR-011**: A failed refresh caused by an HTTP error, timeout, invalid JSON, cancellation, or invalid top-level schema MUST leave game and parking content usable and retain the prior successful snapshot subject to the 12-hour retained-forecast rule; a valid response with zero valid periods is a successful empty refresh that removes prior forecasts for unmatched games.
- **FR-012**: The system MUST not expose weather-provider URLs, raw payloads, exception details, credentials, or stack traces to visitors.
- **FR-013**: Weather retrieval MUST occur in a background refresh path; page rendering MUST read persisted or in-process snapshots and MUST NOT synchronously call weather.gov.
- **FR-014**: Weather data MUST be refreshable without changing existing game and parking listing identifiers.
- **FR-015**: The system MUST remove seeded weather from the display path; seeded weather values MUST never be displayed.
- **FR-016**: Weather data MUST be associated with the normalized game identity so game and parking spot cards use the same forecast.
- **FR-017**: The system MUST persist successful weather snapshots and refresh metadata in Azure SQL when configured, and reload them after application restart.
- **FR-018**: The system MUST use cancellation-aware requests and bounded provider work consistent with the existing application's background refresh architecture.
- **FR-019**: Weather presentation MUST remain usable in the existing semantic Razor game and parking cards at the supported narrow mobile layout.
- **FR-020**: Each weather.gov request MUST time out after 10 seconds and may be retried at most once only for transient HTTP errors, timeouts, or invalid JSON; cancellation MUST NOT be retried.
- **FR-021**: Weather MUST be refreshed at most once every 60 minutes using one hourly-forecast request per refresh for all games; page requests MUST never trigger a refresh.
- **FR-022**: Each successful refresh MUST recalculate forecasts for all active upcoming games using their current start times, remove forecasts for unmatched or no-longer-eligible games, and preserve the stable game and parking-listing identifiers.
- **FR-023**: After a failed refresh, a retained forecast MUST be displayed only when its saved period still contains the game's current start and its age is no more than 12 hours; it MUST be labeled `Forecast as of <time> ET`. Older retained forecasts MUST display `Forecast unavailable` instead of old values.
- **FR-024**: Forecast rows are derived data and MUST NOT be referenced by parking listings; rows for inactive, canceled, or already-started games MAY be deleted.
- **FR-025**: Cancellation MUST stop the in-flight request without retrying, discard partial results, leave the last successful snapshot unchanged, and allow the hosted worker to exit cleanly without logging an error.
- **FR-026**: Information and Warning logs MUST contain only provider name, attempt number, error type name, HTTP status code when present, and counts of skipped malformed periods; they MUST NOT contain request URLs, User-Agent contact values, response bodies, exception messages, or stack traces.

### Key Entities

- **HourlyForecastPeriod**: A provider forecast period containing start/end instants, temperature, unit, precipitation probability, and short forecast.
- **GameWeatherForecast**: The normalized weather snapshot associated with one normalized home-game identifier, including selected game-time conditions and retrieval metadata.
- **WeatherRefreshState**: Provider-level metadata recording the latest attempt, successful refresh, and safe failure state without storing raw payloads or sensitive data.

## Success Criteria

### Measurable Outcomes

- **SC-001**: Every eligible game and associated parking spot card displays either matching game-time weather details or the exact forecast-horizon message, without seeded weather values.
- **SC-002**: Automated tests verify User-Agent presence, UTC containment period selection, precipitation threshold boundaries, missing-data fallback, retained-snapshot behavior, provider failure handling, and both card projections.
- **SC-003**: Page requests make zero synchronous weather.gov calls and continue rendering existing game and parking content when weather.gov is unavailable.
- **SC-004**: Successful weather snapshots survive application restart through Azure SQL persistence when configured, while weather refresh remains associated with the same game identifier.
- **SC-005**: The weather integration introduces no regression in existing parking, reservation, rating, sorting, or schedule behavior.

## Assumptions

- The existing schedule catalog and normalized `HomeGame.Id` are the source of stable game identity.
- The downtown Cincinnati weather.gov grid point is representative for Paycor Stadium, Great American Ball Park, and TQL Stadium as specified.
- Existing background refresh and persistence patterns are reused rather than introducing page-time external calls.
- The weather.gov service's hourly forecast horizon is variable and approximately seven days; period containment determines availability.
- Temperature is displayed using the provider's supplied unit; unit conversion and localization are out of scope.
- The application name and contact used in `User-Agent` are provided through non-secret configuration and are safe to send to weather.gov.
- Existing Razor Pages game and parking card layouts are extended rather than replaced.
- Secrets and production connection strings remain outside source control.

