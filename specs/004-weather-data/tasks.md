# Tasks: Game-Time Weather Data

**Input**: `spec.md`, `plan.md`, `research.md`, `data-model.md`, `contracts/weather-feed.md`, and `quickstart.md`
**Tests**: Required before corresponding implementation tasks by the project constitution.

## Phase 1: Setup

- [x] T001 Confirm the existing .NET 10 Razor Pages test project and shared test fixtures can inject deterministic HTTP handlers, clocks, and EF Core SQLite contexts in `QC Spot.Tests/Services/WeatherTestSupport.cs`.
- [x] T002 [P] Add non-secret weather configuration placeholders for endpoint, application name/contact User-Agent, timeout, and refresh interval in `QC Spot/appsettings.json`.
- [x] T003 [P] Define weather provider constants and safe visitor-facing messages in `QC Spot/Services/WeatherContracts.cs`.

## Phase 2: Foundational Infrastructure

**Purpose**: Establish the normalized weather model, unchanged provider interface, persistence boundary, and read path before user-story work.

- [ ] T004 [P] [US1] Write model tests for available and unavailable weather states, required temperature/unit/summary fields, precipitation guidance, timestamps, and stable `HomeGameId` association in `QC Spot.Tests/Services/WeatherForecastModelTests.cs`.
- [x] T005 [P] [US2] Write persistence tests proving weather snapshots reload after a new catalog instance, use `HomeGame.Id` from `HomeGameIdentity`, and preserve the associated game identity in `QC Spot.Tests/Services/WeatherForecastPersistenceTests.cs`.
- [x] T006 [P] [US3] Write read-path tests proving `IWeatherForecastProvider.GetForecast(Guid)` performs no HTTP work and returns retained snapshots in `QC Spot.Tests/Services/WeatherForecastProviderTests.cs`.
- [x] T007 Add the normalized game-weather snapshot and provider refresh-state entities in `QC Spot/Models/` with unique game association, timestamps, safe status metadata, and no raw payload storage.
- [x] T008 Add EF Core DbSets, mappings, indexes, and migration for weather snapshots and refresh state in `QC Spot/Data/QcSpotDbContext.cs` and `QC Spot/Data/Migrations/`.
- [x] T009 Implement the thread-safe weather catalog that preserves `IWeatherForecastProvider`, loads persisted snapshots on first read, and keys weather rows by `HomeGame.Id` produced by `HomeGameIdentity` without changing game or listing IDs in `QC Spot/Services/WeatherForecastCatalog.cs`.

## Phase 3: User Story 1 - View Game-Time Weather (P1)

**Goal**: Show the valid weather period containing each game's start time on both game and parking spot cards.

**Independent Test**: Supply deterministic hourly periods around a game start and verify both card projections show the same normalized weather and guidance.

### Tests for User Story 1

- [x] T010 [P] [US1] Add weather.gov JSON parser tests for `properties.periods[]`, all required fields, valid period normalization, and invalid-period skipping in `QC Spot.Tests/Services/WeatherForecastClientTests.cs`.
- [x] T011 [P] [US1] Add UTC containment tests for `startTime <= game start < endTime`, exact start/end boundaries, offset normalization, duplicate periods, current-start re-matching after rescheduling, and no-match behavior in `QC Spot.Tests/Services/WeatherForecastMatchingTests.cs`.
- [x] T012 [P] [US1] Add precipitation threshold tests for 20 and 21 percent and exact required guidance messages in `QC Spot.Tests/Services/WeatherForecastMatchingTests.cs`.
- [x] T013 [P] [US1] Add game-card and parking-card projection tests for temperature, provider unit, short forecast, precipitation guidance, and shared `HomeGame.Id` association in `QC Spot.Tests/Pages/IndexWeatherTests.cs`.

### Implementation for User Story 1

- [x] T014 [P] [US1] Implement the weather.gov HTTP client with the configured endpoint, required application-name/contact `User-Agent`, cancellation token, 10-second timeout, and at most one retry only for transient HTTP errors, timeouts, or invalid JSON; cancellation must not retry in `QC Spot/Services/WeatherForecastClient.cs`.
- [x] T015 [US1] Implement period parsing and UTC containment matching against normalized games, including required-field validation and the two precipitation guidance messages in `QC Spot/Services/WeatherForecastNormalizer.cs`.
- [x] T016 [US1] Extend the existing weather forecast model/projection without changing `IWeatherForecastProvider`, and remove seeded weather values from the display path in `QC Spot/Models/WeatherForecast.cs` and `QC Spot/Services/SeededHomeGameCatalog.cs`.
- [x] T017 [US1] Update `QcSpotMarketplace` and the Razor game and parking cards to use the normalized weather snapshot and exact fallback/guidance text in `QC Spot/Services/QcSpotMarketplace.cs` and `QC Spot/Pages/Index.cshtml`.

## Phase 4: User Story 2 - Handle Forecast Horizon (P1)

**Goal**: Preserve game and parking content while clearly indicating when no weather period contains a game's start.

**Independent Test**: Supply no matching periods and verify both card types show `Forecast available closer to game day` without seeded values.

- [x] T018 [P] [US2] Add no-match, empty-period, missing-property, invalid-JSON, unavailable-provider, stale-retained, and current-start-mismatch page projection tests in `QC Spot.Tests/Pages/IndexWeatherTests.cs`.
- [x] T019 [US2] Implement unavailable forecast projection with `Forecast available closer to game day`, retained-forecast labeling as `Forecast as of <time> ET` when no more than 12 hours old, `Forecast unavailable` when older, and provider-diagnostic exclusion in `QC Spot/Services/WeatherForecastCatalog.cs` and `QC Spot/Pages/Index.cshtml`.
- [ ] T020 [P] [US2] Add responsive and semantic markup assertions for weather content on game and parking cards at the existing narrow mobile layout in `QC Spot.Tests/Integration/WeatherPageIntegrationTests.cs`.

## Phase 5: User Story 3 - Background Refresh and Resilience (P1)

**Goal**: Refresh weather without blocking pages, send compliant requests, retain successful data after failures, and persist results.

**Independent Test**: Run a successful refresh, fail a later refresh, restart the catalog, and verify the last successful weather remains available without page-time HTTP calls.

- [x] T021 [P] [US3] Add User-Agent, endpoint, 10-second timeout, one transient-only retry, cancellation, HTTP failure, malformed response, and valid-empty response tests in `QC Spot.Tests/Services/WeatherRefreshWorkerTests.cs`.
- [x] T022 [P] [US3] Add provider retention tests proving failed refreshes preserve the last successful snapshot, retained values require a containing current-start period and age no more than 12 hours, older values show `Forecast unavailable`, and valid empty responses replace available weather in `QC Spot.Tests/Services/WeatherRefreshWorkerTests.cs`.
- [x] T023 [P] [US3] Add Azure SQL/SQLite restart tests proving normalized weather snapshots and refresh metadata reload by stable `HomeGame.Id` from `HomeGameIdentity`, while inactive/started games are not displayed and forecast rows are not listing references, in `QC Spot.Tests/Services/WeatherForecastPersistenceTests.cs`.
- [x] T024 Implement the background weather refresh worker with a 60-minute minimum interval, one request per refresh for all games, cancellation-aware execution, clean cancellation without error logging, safe structured logging, and no page-request execution in `QC Spot/Services/WeatherRefreshWorker.cs`.
- [x] T025 Implement successful snapshot replacement by recalculating all active upcoming games from their current start times, re-matching rescheduled games, removing unmatched and ineligible forecasts, retaining failed-refresh snapshots under the 12-hour/current-containment rules, and persisting only after the replacement can be published consistently in `QC Spot/Services/WeatherForecastCatalog.cs`.
- [x] T026 Register the weather client, catalog, worker, configuration, and unchanged `IWeatherForecastProvider` service in `QC Spot/Program.cs`.
- [ ] T026a [US3] Add safe structured logging assertions proving Information/Warning logs contain only provider name, attempt number, error type name, optional HTTP status code, and skipped-malformed-period counts, with URLs, User-Agent contacts, bodies, exception messages, and stack traces excluded in `QC Spot.Tests/Services/WeatherRefreshWorkerTests.cs`.
- [ ] T027 Add the EF migration/startup validation and ensure Azure SQL deployment can read/write weather snapshot tables without persisting raw responses in `QC Spot/Data/Migrations/` and deployment configuration.

## Phase 6: Polish and Cross-Cutting Validation

- [ ] T028 [P] Add provider contract integration coverage for the documented weather.gov response shape and required-field behavior in `QC Spot.Tests/Integration/WeatherFeedContractTests.cs`.
- [ ] T029 [P] Add Razor Page integration coverage proving game and parking cards render the same weather data and page requests make zero weather.gov calls in `QC Spot.Tests/Integration/WeatherPageIntegrationTests.cs`.
- [ ] T030 [P] Review accessibility, semantic markup, exact user-facing messages, and 375px layout compatibility for both card types in `QC Spot/Pages/Index.cshtml` and `QC Spot/wwwroot/css/site.css`.
- [ ] T031 Run the weather quickstart verification checklist with deterministic fixtures and record deferred environment-dependent risks in `specs/004-weather-data/quickstart.md`.
- [x] T032 Run the complete MSTest suite and solution build; resolve regressions across parking, reservations, ratings, sorting, schedules, and weather.

## Dependencies and Execution Order

- Phase 1 has no dependencies.
- Phase 2 depends on Phase 1 and blocks all user stories.
- User Stories 1–3 depend on Phase 2; US1 establishes normalized weather projections, US2 extends fallback presentation, and US3 adds refresh/persistence resilience.
- Phase 6 depends on all required user stories.
- Within each story, tests must be written and failing before the corresponding implementation tasks.

## Parallel Opportunities

- T002–T003 can run in parallel.
- T004–T006 can run in parallel.
- T010–T013 can run in parallel.
- T018 and T020 can run in parallel.
- T021–T023 can run in parallel.
- T028–T030 can run in parallel after the user stories are integrated.

## Implementation Strategy

1. Complete setup and foundational models, persistence, and read seams.
2. Deliver US1 with deterministic parser/matching tests and both card projections.
3. Deliver US2 with exact no-forecast messaging and visitor-safe behavior.
4. Deliver US3 with background refresh, User-Agent compliance, retention, and Azure SQL persistence.
5. Run cross-cutting integration, quickstart, full test, and build validation before completion.

## Implementation Status (2026-11-28)

25 of 33 tasks complete. Build: 0 warnings, 0 errors. Tests: 129 passed, 0 failed, 0 skipped (24 weather tests).

**Design note**: the catalog keeps the latest hourly periods and matches each game when a page reads it, so games loaded or rescheduled after a refresh get the correct period without another weather.gov call. Per-game rows in Azure SQL cover the gap between a restart and the first successful refresh.

**Actual file locations**:

- HTTP client, parsing, User-Agent, matching, precipitation guidance: `QC Spot/Services/WeatherFeedClient.cs` (planned as `WeatherForecastClient.cs` and `WeatherForecastNormalizer.cs`)
- Catalog, retention, 12-hour rule, persistence, refresh worker: `QC Spot/Services/WeatherForecastCatalog.cs` (worker planned as `WeatherRefreshWorker.cs`)
- Card text shared by game and parking cards: `WeatherDisplay` in `QC Spot/Services/WeatherContracts.cs`
- Tests: `WeatherFeedClientTests.cs`, `WeatherForecastCatalogTests.cs`, `WeatherTestSupport.cs` in `QC Spot.Tests/Services`

**Still open**:

- T004: no dedicated model test file; model states are covered by catalog and display tests
- T020, T030: 375px layout and accessibility not reviewed in a browser
- T026a: logging content is limited in code but not asserted by tests
- T027: Azure SQL deployment permissions for the new tables not reviewed
- T028, T029: no integration test project coverage (page behavior is tested through `IndexModel`)
- T031: `quickstart.md` verification not run
- Set `Weather:Contact` in `appsettings.json` (currently the placeholder `weather@example.invalid`) before deploying

## Phase 7: Convergence

- [x] T033 Add a dedicated page-model test proving the upcoming game card exposes the same normalized game-time weather lines and exact precipitation guidance as the associated parking projection through `IndexModel.WeatherLines(Guid)` per US1/AC1 and US1/AC2 (covered by `GameCardAndParkingCardShowTheSameForecast` in `QC Spot.Tests/Services/WeatherForecastCatalogTests.cs`)
