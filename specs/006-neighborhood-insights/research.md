# Research: Neighborhood Insights

## Decision: Reuse the weather/schedule refresh architecture

**Rationale**: Features 003 and 004 already establish the project's preferred separation between typed external clients, in-memory catalogs, Azure SQL snapshots, hosted refresh workers, and request-time local reads. Neighborhood insights should follow those boundaries to minimize regression risk and preserve page performance.

**Alternatives considered**: Calling Metro Biz Advisor from `IndexModel` was rejected because page requests must never depend on the external service. A separate application or storage system was rejected because the feature must use the existing .NET 10 Razor Pages and EF Core/Azure SQL stack.

## Decision: Typed HttpClient with bounded retry

**Rationale**: `NeighborhoodInsightsClient` can centralize endpoint construction, JSON parsing, safe error classification, timeout behavior, and one retry for transient failures. The existing recycling HTTP handler pattern will be reused. Caller cancellation propagates immediately and is never retried.

**Alternatives considered**: Generic `HttpClient` calls from the worker were rejected because they weaken test seams and duplicate provider concerns. More than one retry was rejected to keep refresh latency bounded and avoid unnecessary load on a student-hosted service.

## Decision: Validate, normalize, deduplicate, then publish

**Rationale**: The catalog will parse each item independently, skip malformed items, trim neighborhood/business type values, interpret timestamp strings without an offset as UTC, deduplicate case-insensitively by neighborhood, resolve equal timestamps by highest overall score, sort by overall score descending then neighborhood name ascending, and cap the displayed collection at 10. The catalog publishes the complete valid snapshot to memory before attempting persistence so page reads see a successful refresh even if the database write fails; the previous snapshot remains available on provider failure.

**Alternatives considered**: Rejecting the entire response when one item is malformed was rejected because the requirements explicitly preserve valid items. Keeping duplicate neighborhoods was rejected because it creates ambiguous displayed scores.

## Decision: Persist normalized rows plus one refresh-state row

**Rationale**: A `NeighborhoodInsightSnapshots` table stores the latest normalized rows, while a provider-keyed refresh-state row stores last attempt, last success, failure category, and snapshot timestamp metadata. This mirrors weather persistence and allows restart fallback without storing raw provider response bodies.

**Alternatives considered**: Persisting the raw JSON was rejected for privacy, schema stability, and unnecessary storage. Storing only in memory was rejected because restart fallback is required.

## Decision: JSON envelope with metadata and items

**Rationale**: `/neighborhood-insights.json` returns an object with `updatedAt`, `isStale`, and `items`, allowing consumers to understand freshness while receiving the same limited rows shown in the page. `updatedAt` is null when no snapshot exists. The schema is checked into `wwwroot/schemas`.

**Alternatives considered**: A top-level array was rejected because it cannot carry freshness metadata without an additional convention.

## Decision: No new packages

**Rationale**: `System.Text.Json`, `HttpClientFactory`, EF Core SQL Server/SQLite support, MSTest, and existing time-formatting utilities are sufficient. Deterministic fake handlers and SQLite fixtures keep tests offline.

**Alternatives considered**: Adding a JSON schema validation package or retry library was rejected to preserve the project's minimized dependency constraint; contract tests can validate the documented schema shape directly.

## Decision: Eastern Time display through existing application conventions

**Rationale**: The source timestamp is normalized to UTC and formatted with the application's existing Eastern Time helper. This handles daylight-saving transitions consistently with schedules and weather.

**Alternatives considered**: Formatting in server local time was rejected because Azure hosting time zones are not a reliable product contract.

## Open operational assumptions resolved

- A valid top-level array containing zero valid retained items is a successful empty snapshot.
- Equal `savedAtUtc` duplicates retain the highest `overallScore`.
- No snapshot produces an unavailable page message and a JSON response with `updatedAt: null`, `isStale: false`, and an empty `items` array.
- The first worker execution loads persisted data before attempting refresh; no request path loads or refreshes the database.
