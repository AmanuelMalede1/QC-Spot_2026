# Tasks: Neighborhood Insights

**Input**: Design documents from `/specs/006-neighborhood-insights/`
**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md

**Tests**: Required by the project constitution. Write each applicable test before implementation and confirm it fails for the expected reason.

## Phase 1: Setup

**Purpose**: Establish feature-specific options, contracts, test seams, and configuration without changing existing feature behavior.

- [ ] T001 [P] Create `NeighborhoodInsightsOptions` with endpoint, 60-minute refresh interval, 10-second timeout, and fixed 2-second retry delay defaults in `QC Spot/Services/NeighborhoodInsightsOptions.cs`.
- [ ] T002 [P] Create provider/feed DTOs and read-model contracts for the normalized snapshot and JSON envelope in `QC Spot/Services/NeighborhoodInsightsContracts.cs`.
- [ ] T003 [P] Add `NeighborhoodInsights` configuration binding and validate safe positive timeout/interval settings in `QC Spot/Program.cs` without changing existing registrations.
- [ ] T004 [P] Add offline fake HTTP handler and shared SQLite-in-memory test fixture helpers in `QC Spot.Tests/Services/NeighborhoodInsightsTestHelpers.cs`.
- [ ] T005 [P] Add the checked-in JSON Schema as the application content file at `QC Spot/wwwroot/schemas/neighborhood-insights.json` and confirm it is copied/published with the Razor Pages application.

## Phase 2: Foundational Persistence and Contracts

**Purpose**: Implement the shared data model and persistence foundation required by all user stories.

- [ ] T006 [P] Write SQLite model-configuration tests for snapshot columns, UTC timestamp fields, provider-keyed refresh state, and indexes in `QC Spot.Tests/Integration/NeighborhoodInsightsPersistenceTests.cs`.
- [ ] T007 [P] Write catalog state tests for current, valid-empty, stale, unavailable, and publish-before-save failure semantics in `QC Spot.Tests/Services/NeighborhoodInsightsCatalogTests.cs`.
- [ ] T008 Create `NeighborhoodInsightSnapshot` and `NeighborhoodInsightRefreshState` entities from `data-model.md` in `QC Spot/Models/NeighborhoodInsightSnapshot.cs` and `QC Spot/Models/NeighborhoodInsightRefreshState.cs`.
- [ ] T009 Extend `QC Spot/Data/QcSpotDbContext.cs` with only the neighborhood DbSets and explicit mappings/indexes required by the data model.
- [ ] T010 Generate and inspect an additive EF Core migration for `NeighborhoodInsightSnapshots` and the provider refresh-state table in `QC Spot/Data/Migrations/`.
- [ ] T011 Add `NeighborhoodInsightsSnapshotStore` persistence replacement and startup-load helpers used by the catalog, preserving all existing tables and mappings, in `QC Spot/Data/NeighborhoodInsightsSnapshotStore.cs`.

**Checkpoint**: The entities, mappings, additive migration, SQLite fixture, and state contract tests are ready before provider or page implementation.

## Phase 3: User Story 1 - Help Fans Compare Neighborhoods (P1)

**Goal**: Display a validated, sorted, deduplicated, accessible neighborhood insight section and expose the local JSON projection.

**Independent Test**: Seed a deterministic valid feed response and verify the home page and JSON endpoint expose the same top-10 sorted rows, scores, attribution, and schema-compliant envelope.

### Tests first

- [ ] T012 [P] [US1] Write fake-handler client tests for the configured GET endpoint, JSON array parsing, 10-second timeout, transient 5xx/408/429/network retry, exactly one retry after 2 seconds, and no retry on caller cancellation in `QC Spot.Tests/Services/NeighborhoodInsightsClientTests.cs`.
- [ ] T013 [P] [US1] Write catalog normalization tests for trimming, case-insensitive neighborhood identity, latest timestamp selection, equal-timestamp highest-score selection, equal-timestamp/equal-score first-row retention, malformed-item skipping, score validation, deterministic sorting, and the 10-row limit in `QC Spot.Tests/Services/NeighborhoodInsightsCatalogTests.cs`.
- [ ] T014 [P] [US1] Write Razor page tests for the section heading, caption, `<th scope="col">` headers, `role="status"` messages, score formatting, attribution, and phone-width-friendly markup in `QC Spot.Tests/Integration/NeighborhoodInsightsPageTests.cs`.
- [ ] T015 [P] [US1] Write JSON endpoint tests for the `{ updatedAt, isStale, items }` envelope, local-only reads, displayed-row parity, and schema-invalid additional properties/missing fields/out-of-range scores in `QC Spot.Tests/Pages/NeighborhoodInsightsJsonTests.cs`.

### Implementation

- [ ] T016 [US1] Implement `NeighborhoodInsightsClient` as a typed HttpClient using the existing `RecyclingHandler`, options-bound timeout, safe structured logging, JSON parsing, and one 2-second transient retry in `QC Spot/Services/NeighborhoodInsightsClient.cs`.
- [ ] T017 [US1] Implement `NeighborhoodInsightsCatalog` validation, normalization, deduplication, deterministic sorting, top-10 projection, immutable in-memory snapshot reads, and current/valid-empty state publication in `QC Spot/Services/NeighborhoodInsightsCatalog.cs`.
- [ ] T018 [US1] Implement catalog persistence with publish-before-save ordering, snapshot replacement, refresh-state updates, safe save-failure handling, and retention of the published in-memory snapshot in `QC Spot/Services/NeighborhoodInsightsCatalog.cs`.
- [ ] T019 [US1] Integrate the catalog read projection into `QC Spot/Pages/Index.cshtml.cs` without adding page-time provider or database calls and without changing existing marketplace handlers.
- [ ] T020 [P] [US1] Write markup-only responsive validation tests asserting the rendered markup contains a Bootstrap `table-responsive` wrapper, the table caption, and `<th scope="col">` headers in `QC Spot.Tests/Integration/NeighborhoodInsightsPageTests.cs`; leave page-overflow validation to manual Chrome DevTools checks at Pixel 7 (`412x915`) and iPhone 14 (`390x844`) without adding packages.
- [ ] T021 [US1] Add the accessible Neighborhood insights section to `QC Spot/Pages/Index.cshtml` with the Bootstrap `table-responsive` wrapper, responsive phone-width markup, required columns, exact messages, `role="status"`, ET formatting, and no horizontal page scrolling; page overflow is validated manually per FR-007.
- [ ] T022 [US1] Add the local-only `/neighborhood-insights.json` Razor Pages endpoint in `QC Spot/Pages/NeighborhoodInsightsJson.cshtml.cs` using the catalog projection and strict JSON response shape.
- [ ] T023 [US1] Register the typed client, catalog, and JSON endpoint services in `QC Spot/Program.cs` while preserving existing feature registrations.

**Checkpoint**: Run all US1 client, catalog, page, endpoint, SQLite, and schema tests. Confirm the page and JSON endpoint never issue feed requests during requests.

## Phase 4: User Story 3 - Keep Parking Available During Service Outages (P1)

**Goal**: Refresh in the background, retain last-good data, distinguish stale/unavailable/valid-empty states, and preserve the existing parking experience during failures.

**Independent Test**: Publish a successful snapshot, fail the next refresh, restart with persisted data, and verify stale fallback, no-snapshot messaging, structured logs, and unchanged parking behavior.

### Tests first

- [ ] T024 [P] [US3] Write refresh worker tests for initial persisted load, periodic execution, cancellation, and safe worker failure handling in `QC Spot.Tests/Services/NeighborhoodInsightsRefreshWorkerTests.cs`.
- [ ] T025 [P] [US3] Write concurrency tests proving only one refresh runs at a time and a concurrent refresh request is skipped without a second provider call or overlapping persistence operation in `QC Spot.Tests/Services/NeighborhoodInsightsCatalogTests.cs`.
- [ ] T026 [P] [US3] Write fallback tests for timeout/HTTP/malformed-feed failure, previous snapshot retention, `isStale: true`, no-snapshot `updatedAt: null`/`isStale: false`, valid-empty `isStale: false`, and exact page messages in `QC Spot.Tests/Integration/NeighborhoodInsightsPageTests.cs`.
- [ ] T027 [P] [US3] Write structured logging tests for distinct refresh-attempted, refresh-succeeded, stale-data-retained, data-unavailable, and snapshot-save-failed event categories using only safe fields in `QC Spot.Tests/Services/NeighborhoodInsightsCatalogTests.cs`.
- [ ] T028 [P] [US3] Write regression integration coverage proving existing listing, reservation, rating, schedule, weather, geocoding, sorting, team-filter, and open-spots behavior remains unchanged in `QC Spot.Tests/Integration/NeighborhoodInsightsPageTests.cs` or the existing regression test locations.

### Implementation

- [ ] T029 [US3] Implement `NeighborhoodInsightsRefreshWorker` with `BackgroundService`, options-driven `PeriodicTimer`, startup `LoadAsync`, cancellation-safe refresh calls, and no overlapping execution in `QC Spot/Services/NeighborhoodInsightsRefreshWorker.cs`.
- [ ] T030 [US3] Complete catalog failure-state transitions and safe structured event logging for attempted, succeeded, stale-retained, unavailable, and save-failed outcomes in `QC Spot/Services/NeighborhoodInsightsCatalog.cs`.
- [ ] T031 [US3] Register `NeighborhoodInsightsRefreshWorker` as a hosted service in `QC Spot/Program.cs` without altering existing schedule or weather workers.
- [ ] T032 [US3] Add or update the stale, empty, unavailable, and restart persistence projections in `QC Spot/Pages/Index.cshtml` and `QC Spot/Pages/NeighborhoodInsightsJson.cshtml.cs` to match FR-013 and FR-013a.

**Checkpoint**: Run all US3 failure, concurrency, worker, persistence, logging, and full regression tests. Confirm the core parking experience remains available when the external feed fails.

## Phase 5: User Story 2 - Help Homeowners Understand Demand (P2)

**Goal**: Make persisted, privacy-safe neighborhood context available alongside the existing parking experience after restart without exposing private host data.

**Independent Test**: Load a persisted snapshot containing a homeowner's neighborhood and verify the same public fields are available from the page and JSON endpoint without provider calls or private host fields.

### Tests first

- [ ] T033 [P] [US2] Write restart/persistence tests using SQLite in-memory storage to verify saved rows load before refresh and remain available when the feed is unavailable in `QC Spot.Tests/Integration/NeighborhoodInsightsPersistenceTests.cs`.
- [ ] T034 [P] [US2] Write privacy and projection tests proving page/JSON output contains only documented neighborhood fields and no homeowner names, raw feed data, provider diagnostics, or private host data in `QC Spot.Tests/Pages/NeighborhoodInsightsJsonTests.cs`.

### Implementation

- [ ] T035 [US2] Complete the persisted snapshot load path and immutable catalog projection for restart availability in `QC Spot/Services/NeighborhoodInsightsCatalog.cs`.
- [ ] T036 [US2] Complete the homeowner-facing page and JSON projection integration without changing existing listing, reservation, or host workflows in `QC Spot/Pages/Index.cshtml` and `QC Spot/Pages/Index.cshtml.cs`.

**Checkpoint**: Run US2 persistence, privacy, page, and JSON tests independently after the US3 foundation is present.

## Phase 6: Polish and Cross-Cutting Validation

- [ ] T037 [P] Align `specs/006-neighborhood-insights/quickstart.md` with the final configuration names, fixed retry delay, schema validation cases, responsive accessibility checks, concurrency checks, and structured log events.
- [ ] T038 [P] Review `QC Spot/wwwroot/schemas/neighborhood-insights.json` against the JSON contract: required envelope fields, `additionalProperties: false`, required item fields, maximum 10 items, and 0–100 score limits.
- [ ] T039 Run the complete `QC Spot.Tests` suite and record any regression findings.
- [ ] T040 Build the solution and inspect the generated EF migration for additive-only changes.
- [ ] T041 Run every validation scenario in `specs/006-neighborhood-insights/quickstart.md`, ensuring no live Metro Biz Advisor calls occur.
- [ ] T042 Review changed files for source-control safety, privacy-safe logs, cancellation handling, and compliance with `.specify/memory/constitution.md`.

---

## Dependencies & Execution Order

### Phase Dependencies

- **Phase 1: Setup** has no dependencies and can start immediately.
- **Phase 2: Foundational Persistence and Contracts** depends on Phase 1 and blocks all user stories.
- **Phase 3: User Story 1** depends on Phase 2 and delivers the MVP page/API experience.
- **Phase 4: User Story 3** depends on Phase 2 and may proceed in parallel with US1 only if the catalog and page integration boundaries are coordinated; otherwise complete US1 first.
- **Phase 5: User Story 2** depends on Phase 2 and the catalog persistence foundation; it follows US3 because outage fallback is release-critical, while homeowner restart/privacy integration can proceed after resilience is complete.
- **Phase 6: Polish and Cross-Cutting Validation** depends on all desired user stories being complete.

### User Story Dependencies

- **US1 (P1)**: Depends on foundational entities, mappings, migration, options, contracts, and test fixtures. Independently testable as the MVP.
- **US3 (P1)**: Depends on the catalog and persistence interfaces from Phase 2; validates refresh/failure behavior and existing-feature regression boundaries.
- **US2 (P2)**: Depends on persisted snapshot loading and the catalog projection; it follows US3 because outage fallback is release-critical, and remains independently testable with SQLite after the foundation exists.

### Within Each User Story

- Write tests before implementation and confirm the expected failure.
- Create models and persistence mappings before services.
- Implement the typed client before the catalog refresh path.
- Implement catalog reads before Razor page/API projections.
- Complete focused story tests before moving to the next story.

### Parallel Opportunities

- T001–T005 can run in parallel because they target separate options, contracts, test helpers, configuration, and schema files.
- T006–T007 can run in parallel with T008–T009 once the data model is agreed; T010–T011 depend on the entity/mapping shape.
- T012–T015 and T020 can run in parallel because they target separate client, catalog, page, endpoint, and responsive markup concerns; T021 depends on the responsive markup tests being established.
- T024–T028 can run in parallel because they target worker, concurrency, fallback, logging, and regression coverage.
- T033–T034 can run in parallel with each other.
- T037–T038 can run in parallel before final test/build validation.

## Implementation Strategy

### MVP First

1. Complete Phase 1 setup.
2. Complete Phase 2 persistence and contract foundation.
3. Complete Phase 3 User Story 1.
4. Run the independent US1 checkpoint and demonstrate the page plus JSON endpoint with fake HTTP/SQLite data.
5. Continue to US3 resilience and US2 restart/privacy behavior.

### Incremental Delivery

1. Foundation: options, entities, EF migration, fixtures, and schema.
2. MVP: typed client, catalog normalization, accessible page section, and local JSON endpoint.
3. Resilience: background worker, retry/fallback/concurrency states, safe lifecycle logs, and regression coverage.
4. Persistence/privacy: restart availability and homeowner-safe projection.
5. Final: quickstart, schema, responsive accessibility, full tests, build, migration review, and constitution review.

## Notes

- `[P]` means the task can run in parallel with other tasks in the same phase when file conflicts are avoided.
- `[US1]`, `[US2]`, and `[US3]` provide traceability to the specification's user stories.
- No task authorizes live provider calls in automated tests.
- Existing listing, reservation, rating, schedule, weather, geocoding, sorting, team-filter, and open-spots behavior must remain unchanged.
- `/speckit-implement` should process tasks in dependency order and preserve the unchecked checklist state until each task is completed.
