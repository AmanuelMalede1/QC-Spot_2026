# Implementation Plan: Neighborhood Insights

**Branch**: `Neighborhood-Insights` | **Date**: 2026-11-28 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/006-neighborhood-insights/spec.md`

## Summary

Consume the Metro Biz Advisor IS 7024 student JSON history feed through a typed `NeighborhoodInsightsClient`, normalize and deduplicate valid records in a `NeighborhoodInsightsCatalog`, persist the latest snapshot and refresh state to Azure SQL, and refresh it through a cancellable `NeighborhoodInsightsRefreshWorker` every 60 minutes. Razor Pages and `/neighborhood-insights.json` read only the local in-memory snapshot; they never call the external feed or database during requests. A valid snapshot is published before persistence, and failed refreshes retain the last good data with stale messaging.

## Technical Context

**Language/Version**: C# with .NET 10 and nullable reference types

**Primary Dependencies**: ASP.NET Core Razor Pages, `HttpClientFactory`, `System.Text.Json`, Entity Framework Core 10 SQL Server, existing MSTest and SQLite test infrastructure

**Storage**: Azure SQL through the existing `QcSpotDbContext`; additive `NeighborhoodInsightSnapshots` and provider refresh-state tables; SQLite-backed isolated tests

**Testing**: MSTest unit, fake `HttpMessageHandler` contract tests, catalog normalization tests, background worker tests, Razor page/API projection tests, EF Core SQLite persistence tests, and complete regression suite

**Target Platform**: Azure-hosted ASP.NET Core Razor Pages application, locally run in Visual Studio 2026

**Project Type**: Razor Pages web application

**Performance Goals**: Page requests perform zero Metro Biz Advisor or database calls for neighborhood data. Each provider attempt is bounded by a configurable 10-second timeout, with at most one transient retry after a 2-second delay. Refreshes occur no more than once per configured interval, default 60 minutes, and never overlap.

**Constraints**: Preserve all existing listing, reservation, rating, schedule, weather, geocoding, sorting, team-filter, and open-spots behavior. Do not add packages. Never persist raw responses or log URLs, bodies, exception messages, or personal data. Treat source timestamps without offsets as UTC. Caller cancellation must stop without retry.

**Scale/Scope**: One student-project endpoint, a bounded latest-history response, at most 10 displayed rows, one normalized snapshot, one refresh-state row, one home-page section, and one JSON endpoint/schema.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **Code quality**: PASS — typed client, parser/normalizer, catalog, persistence, refresh worker, projection, and Razor/API presentation have separate responsibilities.
- **Test-first delivery**: PASS — plan requires deterministic parser, retry, deduplication, persistence, worker, page, API/schema, and regression tests before completion.
- **Integration/regression coverage**: PASS — fake HTTP, EF SQLite, background refresh, home page, JSON endpoint, and existing feature regression boundaries are covered.
- **Consistent UX**: PASS — the section uses a heading, caption, `<th scope="col">` headers, `role="status"` for empty/unavailable/stale messages, exact fallback messages, Eastern Time attribution, and existing page styling patterns.
- **Performance by design**: PASS — no request-time external/database calls, bounded retry/timeout, periodic refresh, immutable local reads, capped displayed rows, and indexed snapshot queries.
- **Platform/dependency constraints**: PASS — uses existing .NET 10 Razor Pages, EF Core/Azure SQL, HttpClientFactory, System.Text.Json, MSTest, and SQLite packages; no new dependency.

## Project Structure

### Documentation

```text
specs/006-neighborhood-insights/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── metro-biz-advisor-feed.md
│   └── neighborhood-insights-json.md
└── tasks.md                         # created by /speckit-tasks
```

### Source Code

```text
QC Spot/
├── Data/
│   ├── Migrations/                  # additive neighborhood migration
│   └── QcSpotDbContext.cs           # snapshot and refresh-state mappings
├── Models/
│   ├── NeighborhoodInsightSnapshot.cs
│   └── NeighborhoodInsightRefreshState.cs
├── Pages/
│   ├── Index.cshtml                 # accessible Neighborhood insights section
│   ├── Index.cshtml.cs              # local catalog projection only
│   └── NeighborhoodInsightsJson.cshtml.cs  # local JSON envelope endpoint
├── Services/
│   ├── NeighborhoodInsightsClient.cs
│   ├── NeighborhoodInsightsCatalog.cs
│   ├── NeighborhoodInsightsSnapshotStore.cs
│   ├── NeighborhoodInsightsRefreshWorker.cs
│   ├── NeighborhoodInsightsContracts.cs
│   └── NeighborhoodInsightsOptions.cs
├── wwwroot/
│   └── schemas/neighborhood-insights.json
└── Program.cs                        # options, typed client, catalog, worker, endpoint services

QC Spot.Tests/
├── Integration/
│   ├── NeighborhoodInsightsPageTests.cs
│   └── NeighborhoodInsightsPersistenceTests.cs
├── Pages/
│   └── NeighborhoodInsightsJsonTests.cs
└── Services/
    ├── NeighborhoodInsightsClientTests.cs
    ├── NeighborhoodInsightsCatalogTests.cs
    └── NeighborhoodInsightsRefreshWorkerTests.cs
```

**Structure Decision**: Extend the existing single Razor Pages project and test project, mirroring features 003/004. Use a typed client for the external boundary, a catalog as the local read model/persistence coordinator, a hosted worker for refresh, and additive EF Core tables. Existing interfaces and request flows remain unchanged.

`NeighborhoodInsightsClientTests.cs` is the authoritative feed contract test file. `NeighborhoodInsightsSnapshotStore` is the separate persistence class used by the catalog for startup loading and atomic snapshot/refresh-state replacement.

## Design Details

### Refresh and read path

1. `NeighborhoodInsightsRefreshWorker` creates a `PeriodicTimer` from `NeighborhoodInsightsOptions.RefreshInterval`, calls `LoadAsync` before the first refresh, and invokes `RefreshAsync` with the hosted cancellation token.
2. `NeighborhoodInsightsClient` sends the configured history request using the typed HttpClient and performs at most one retry for transient status, timeout, or network failures after a 2-second delay. It propagates caller cancellation.
3. `NeighborhoodInsightsCatalog` admits only one refresh at a time; a concurrent refresh request is skipped. It validates individual items, logs only skipped count/category, trims values, interprets timestamps as UTC, deduplicates by normalized neighborhood, resolves equal timestamps by highest overall score and then first feed row when both timestamp and score are equal, sorts, caps to 10, and creates a successful snapshot even when the retained list is empty.
4. The catalog publishes the successful normalized snapshot to its in-memory reference before saving rows and refresh state. A persistence failure is recorded safely; the published snapshot remains available for page/API reads.
5. A failed provider refresh leaves the previous rows unchanged and marks them stale. With no previous snapshot, the catalog exposes `Neighborhood insights are unavailable right now.` with `updatedAt: null` and `isStale: false`. A successful empty snapshot exposes `No neighborhood insights are available yet.` with `isStale: false`.
6. `IndexModel.OnGet` and all existing handlers obtain neighborhood data only from the catalog. No handler calls the client or database.
7. `/neighborhood-insights.json` maps the same local projection into `{ updatedAt, isStale, items }`; when absent, `updatedAt` is null and items is empty.

### HTTP and retry policy

- Base URL and timeout are options-bound; default endpoint is the Metro Biz Advisor `/api/history`, timeout 10 seconds, refresh interval 60 minutes.
- Retry only once for 5xx, 408, 429, timeout, and network failures, waiting 2 seconds before the retry.
- Do not retry caller cancellation or non-transient statuses.
- A refresh started while another refresh is running is skipped without an overlapping provider call or persistence operation.
- Emit distinct structured events for refresh attempted, refresh succeeded, stale data retained, data unavailable, and snapshot save failed. These events contain only the safe provider, attempt, event/error category, skipped count, and status fields allowed by FR-016.

#### Logging contract

The catalog/worker MUST emit these exact structured event names: `RefreshAttempted`, `RefreshSucceeded`, `StaleDataRetained`, `DataUnavailable`, and `SnapshotSaveFailed`. The only allowed structured fields are `provider`, `attempt`, `eventCategory`, `errorCategory`, `skippedCount`, and `statusCode`. Logs MUST NOT contain URLs, response bodies, exception messages, credentials, tokens, or personal data.
- Parse only the expected top-level array; wrong shape or malformed JSON is a safe refresh failure.
- Never log request URL, response body, raw exception message, or source personal data.

### Persistence and migration

- Add `NeighborhoodInsightSnapshots` with a stable key, normalized fields, source `SavedAtUtc`, and successful `SnapshotUpdatedAtUtc`.
- Add a provider-keyed refresh-state row with last attempt, last success, last error category, and snapshot timestamp.
- Add EF mappings, indexes for neighborhood identity and score/order reads, and one additive migration. `NeighborhoodInsightsSnapshotStore` owns startup loading and snapshot replacement persistence; the catalog uses it rather than embedding persistence queries.
- On persistence replacement, delete/replace the previous snapshot in one transaction, then update refresh state. Existing tables are not changed.

### Presentation and API

- Place `Neighborhood insights` below `Available parking` in `Index.cshtml`.
- Use a semantic `<section>` with a heading, table caption, `<table>`, `<thead>`, `<tbody>`, and `<th scope="col">` header cells. Apply `role="status"` to empty, unavailable, and stale messages so assistive technologies announce them.
- Show neighborhood, business type, safety score with one decimal place, growth score, overall score, and attribution timestamp in ET.
- Show stale data as `Last updated {date} ET`; show a valid empty snapshot as `No neighborhood insights are available yet.`; show no-snapshot state as `Neighborhood insights are unavailable right now.`.
- Wrap the table in a Bootstrap `table-responsive` container so only the table can scroll when necessary and the page cannot scroll horizontally. Keep the table readable at Pixel 7 (`412x915`) and iPhone 14 (`390x844`) widths.
- Add `/neighborhood-insights.json` as a Razor Pages JSON endpoint using the local catalog projection.
- Add `QC Spot/wwwroot/schemas/neighborhood-insights.json` during implementation for the envelope and item fields; the response and items use `additionalProperties: false`, all item fields are required, and all score fields are constrained to 0–100. No schema file is created under `specs/006-neighborhood-insights`.

## Constitution Re-check

- **Code quality**: PASS — responsibilities and contracts are explicit.
- **Test-first delivery**: PASS — every external, persistence, worker, page, and API behavior has a deterministic test target.
- **Integration/regression coverage**: PASS — feature boundaries and existing application behavior are included.
- **Consistent UX**: PASS — accessible table and exact fallback/attribution language are specified.
- **Performance by design**: PASS — request path is local-only and refresh work is bounded/capped.
- **Platform/dependency constraints**: PASS — no new packages or replacement storage architecture.

## Implementation Gates

- Do not modify source code until `speckit.implement` is explicitly issued.
- Generate tests before or alongside each implementation slice.
- Generate and inspect the additive EF migration.
- Run focused tests, the complete `QC Spot.Tests` suite, solution build, and migration validation before completion.
- Confirm no live Metro Biz Advisor calls occur in automated tests.
