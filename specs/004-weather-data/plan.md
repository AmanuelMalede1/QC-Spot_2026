# Implementation Plan: Game-Time Weather Data

**Branch**: `Weather-Data-maledeat` | **Date**: 2026-11-27 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/004-weather-data/spec.md`

## Summary

Integrate the National Weather Service hourly forecast for downtown Cincinnati and associate each valid forecast period with the normalized game whose start instant it contains. The implementation will preserve `IWeatherForecastProvider`, remove seeded weather from the display path, refresh weather in a hosted background worker, persist successful normalized weather snapshots and refresh metadata to Azure SQL, and have Razor Pages synchronously read the in-process/persisted catalog without calling weather.gov.

## Technical Context

**Language/Version**: C# with .NET 10 and nullable reference types

**Primary Dependencies**: ASP.NET Core Razor Pages, `HttpClientFactory`, `System.Text.Json`, Entity Framework Core 10 SQL Server, existing MSTest project

**Storage**: Azure SQL through the existing `QcSpotDbContext`; SQLite-backed isolated tests; in-process concurrent read model for page requests

**Testing**: MSTest unit, HTTP contract, parser, persistence, background-refresh, page-handler, Razor markup, and existing regression tests

**Target Platform**: Azure-hosted ASP.NET Core Razor Pages application, locally run in Visual Studio 2026

**Project Type**: Razor Pages web application

**Performance Goals**: Page requests perform zero weather.gov calls and synchronously read the local catalog; weather refresh is bounded and cancellable; normal page requests preserve the existing under-2-second p95 schedule target.

**Constraints**: Preserve `IWeatherForecastProvider.GetForecast(Guid)`; use the configured application name/contact User-Agent; match UTC period containment; use a 10-second request timeout with at most one retry only for transient HTTP errors, timeouts, or invalid JSON; refresh at most once every 60 minutes with one request serving all games; never refresh from page requests; retain successful weather snapshots after failures subject to the 12-hour retained-forecast rule; treat valid empty responses as successful empty snapshots; never display seeded weather; preserve game/listing IDs; key weather rows by `HomeGame.Id` from `HomeGameIdentity`; do not expose provider diagnostics; use semantic responsive Razor cards.

**Scale/Scope**: One weather.gov endpoint, one bounded hourly response, three Cincinnati venues, one normalized weather result per game, and existing home/parking cards.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **Code quality**: PASS — provider client, parser/normalizer, persisted catalog, background worker, projection, and Razor presentation have separate responsibilities.
- **Test-first delivery**: PASS — plan requires parser, boundary, User-Agent, failure-retention, persistence, page-handler, markup, and regression tests before completion.
- **Integration/regression coverage**: PASS — external HTTP, EF persistence, existing catalog interface, game cards, parking cards, and existing marketplace flows are covered.
- **Consistent UX**: PASS — existing semantic Razor cards are extended with consistent weather details, exact guidance messages, safe fallback text, accessibility semantics, and narrow-screen compatibility.
- **Performance by design**: PASS — no page-time provider calls, bounded cancellation-aware refresh, indexed game association, and synchronous local reads.
- **Platform/dependency constraints**: PASS — uses the existing .NET 10 Razor Pages, EF Core, Azure SQL, HttpClientFactory, and MSTest stack; no new dependency is required.

## Project Structure

### Documentation (this feature)

```text
specs/004-weather-data/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   └── weather-feed.md
└── tasks.md
```

### Source Code (repository root)

```text
QC Spot/
├── Data/
│   ├── Migrations/
│   └── QcSpotDbContext.cs
├── Models/
│   ├── HomeGame.cs
│   ├── ScheduleSnapshot.cs
│   └── WeatherForecast.cs
├── Pages/
│   ├── Index.cshtml
│   └── Index.cshtml.cs
├── Services/
│   ├── IWeatherForecastProvider.cs
│   ├── ScheduleHomeGameCatalog.cs
│   ├── WeatherForecastClient.cs
│   ├── WeatherForecastCatalog.cs
│   └── WeatherRefreshWorker.cs
└── Program.cs

QC Spot.Tests/
├── Integration/
│   ├── WeatherFeedContractTests.cs
│   └── WeatherPageIntegrationTests.cs
├── Pages/
│   └── IndexWeatherTests.cs
└── Services/
    ├── WeatherForecastClientTests.cs
    ├── WeatherForecastCatalogTests.cs
    └── WeatherRefreshWorkerTests.cs
```

**Structure Decision**: Extend the existing single Razor Pages application. Keep `IWeatherForecastProvider` unchanged and add the weather provider, normalized snapshot model, persistence mappings, background worker, and focused tests within the existing project and test project.

## Design Details

### Refresh and read path

1. `WeatherRefreshWorker` invokes the weather refresh service at most once every 60 minutes with a hosted cancellation token; one request serves all games.
2. `WeatherForecastClient` sends the configured User-Agent, uses a 10-second timeout, and performs at most one retry only for transient HTTP errors, timeouts, or invalid JSON.
3. The normalizer validates periods and selects periods by UTC containment for each active upcoming `HomeGame`, keyed by `HomeGame.Id` from `HomeGameIdentity`.
4. Successful results recalculate all active upcoming games using their current start times, publish only after Azure SQL persistence succeeds, and remove old forecasts for unmatched games.
5. Failed refreshes leave the previous successful snapshot unchanged; retained values are shown only when their saved period still contains the current game start and is no more than 12 hours old, with `Forecast as of <time> ET`, otherwise `Forecast unavailable`.
6. Inactive, canceled, or started games are not displayed and their derived weather rows may be deleted; rescheduled games are automatically re-matched on the next successful refresh.
7. Cancellation stops the in-flight request without retrying, discards partial results, leaves the last successful snapshot unchanged, and lets the hosted worker exit without an error log.
8. `GetForecast(Guid)` remains synchronous and returns the current in-process snapshot; the catalog loads persisted snapshots on first use after restart.
9. `QcSpotMarketplace` projections and Razor game cards use the same forecast object, so game and parking spot cards remain consistent.

### Persistence and identity

Weather rows use `HomeGame.Id` as the stable association key. The weather feature never creates or changes parking listing identifiers. Azure SQL migration tables include a unique game association and provider refresh metadata; no raw provider response is persisted.

### Error and logging policy

Provider exceptions are converted to safe refresh categories and logged only with provider name, attempt number, error type name, HTTP status code when present, and skipped-malformed-period counts. Information and Warning logs never include request URLs, User-Agent contact values, response bodies, exception messages, or stack traces. Visitor-facing pages show normalized forecasts, `Forecast as of <time> ET`, `Forecast unavailable`, or `Forecast available closer to game day` according to retention and matching rules.

## Complexity Tracking

No constitution violations or additional projects are required.
