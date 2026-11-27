# Research: Real Cincinnati Home Game Schedules

## Decision: Refresh feeds in a hosted background service

- **Decision**: The application will refresh the three providers outside the Razor Pages request path using a hosted background worker with bounded periodic execution. The home page will read the current catalog/cache synchronously and will never initiate provider HTTP calls.
- **Rationale**: This satisfies the explicit page-load constraint, keeps provider failures isolated, and allows the page to render immediately with persisted or in-memory data.
- **Alternatives considered**:
  - Fetching in `IndexModel.OnGet`: rejected because it couples page latency and availability to external providers.
  - Client-side browser fetches: rejected because it exposes provider dependencies to users and complicates caching, logging, and failure handling.
  - A scheduled Azure-only job: rejected for the first implementation because the web application needs a deployable local/test behavior and an application-owned refresh contract.

## Decision: Persist normalized games in Azure SQL

- **Decision**: Store normalized home games and provider identity in a dedicated EF Core table. Use the existing Azure SQL connection and migration workflow in production; keep the no-connection local/test path deterministic with the existing in-memory store or an isolated test database.
- **Rationale**: Persisted normalized data lets the application show the most recent successful results after a restart or provider outage. A provider-qualified identity prevents collisions while remaining deterministic.
- **Alternatives considered**:
  - Process memory only: rejected because cached games disappear on restart.
  - JSON/file cache: rejected because Azure web instances have ephemeral/local storage and multiple instances would diverge.
  - Provider IDs directly as `Guid`: rejected because MLB and ESPN identifiers have different formats and may collide across providers.

## Decision: Use a provider-qualified deterministic game identity

- **Decision**: Normalize each provider key as a stable source-qualified identity, with a deterministic `Guid` derived from the provider name and source identifier. Persist both the source and source identifier for diagnostics and uniqueness.
- **Rationale**: The same provider event maps to the same application ID across restarts, while equal IDs from different feeds cannot collide. Existing parking listings continue to use the unchanged `Guid` contract.
- **Alternatives considered**:
  - `Guid.NewGuid()` during refresh: rejected because restart changes would orphan listings.
  - A database-generated key: rejected because it depends on insertion order and is not stable when records are recreated.
  - A string ID throughout the application: rejected because `ParkingSpotListing.HomeGameId` and existing interfaces use `Guid`.

## Decision: Parse feeds into a common normalized model

- **Decision**: Implement separate provider adapters for the MLB and ESPN response shapes, then merge validated `HomeGame` records through one catalog refresh path. Reds games are selected by exact venue name; ESPN games are selected by Cincinnati's home competitor.
- **Rationale**: Provider-specific parsing remains isolated, while the rest of the Razor Pages and marketplace code continues to consume the existing `IHomeGameCatalog` and `HomeGame` concepts.
- **Alternatives considered**:
  - Provider-specific models exposed to pages: rejected because it leaks external contracts into the UI and parking workflow.
  - One permissive dynamic parser: rejected because missing-field handling and tests become less explicit.

## Decision: Fail independently and retain the last successful provider snapshot

- **Decision**: Execute provider refreshes independently. A failed provider leaves its last successful normalized records intact; successful refreshes replace only that provider's snapshot. All records are filtered to upcoming games when read.
- **Rationale**: One outage must not remove available games or prevent the page from rendering. Persisting per-provider snapshots makes the behavior consistent across restarts.
- **Alternatives considered**:
  - Replace the entire catalog only when all providers succeed: rejected because one outage would block fresh data from healthy providers.
  - Delete a provider's records on failure: rejected because it conflicts with the clarification to retain the games the application already has.

## Decision: Use Eastern Time only at the presentation boundary

- **Decision**: Persist source instants in UTC and convert to `America/New_York`/Eastern Time when preparing or rendering the page, using the platform time-zone rules for daylight saving time.
- **Rationale**: UTC avoids ambiguous storage and comparison, while the visitor sees the requested local time.
- **Alternatives considered**:
  - Persist a fixed `-05:00` or `-04:00` offset: rejected because it fails across daylight-saving transitions.

## Decision: Preserve existing interface and weather behavior

- **Decision**: Keep `IHomeGameCatalog` unchanged. The replacement catalog remains the implementation registered for the interface and provides the existing forecast lookup behavior required by marketplace projections; the schedule feature does not add a new public catalog method.
- **Rationale**: `SqlQcSpotStore`, `QcSpotMarketplace`, page models, and existing tests already depend on the interface. Avoiding a contract change reduces regression risk.
- **Alternatives considered**:
  - Add refresh methods to `IHomeGameCatalog`: rejected because page consumers should not control provider refreshes and the user explicitly requires preserving the interface.
  - Replace the interface with provider-specific services: rejected because it expands the change across parking and weather flows.
