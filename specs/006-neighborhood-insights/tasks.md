# Tasks: Neighborhood Insights

**Input**: Design documents from `/specs/006-neighborhood-insights/`
**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md

**Tests**: Required by the project constitution. Write each applicable test before implementation and confirm it fails for the expected reason.

## Phase 1: Setup

**Purpose**: Establish feature-specific options, contracts, test seams, and configuration without changing existing feature behavior.

- [x] T001
- [x] T002
- [x] T003
- [x] T004
- [x] T005

## Phase 2: Foundational Persistence and Contracts

**Purpose**: Implement the shared data model and persistence foundation required by all user stories.

- [x] T006
- [x] T007
- [x] T008
- [x] T009
- [x] T010
- [x] T011

**Checkpoint**: The entities, mappings, additive migration, SQLite fixture, and state contract tests are ready before provider or page implementation.

## Phase 3: User Story 1 - Help Fans Compare Neighborhoods (P1)

**Goal**: Display a validated, sorted, deduplicated, accessible neighborhood insight section and expose the local JSON projection.

**Independent Test**: Seed a deterministic valid feed response and verify the home page and JSON endpoint expose the same top-10 sorted rows, scores, attribution, and schema-compliant envelope.

### Tests first

- [x] T012
- [x] T013
- [x] T014
- [x] T015

### Implementation

- [x] T016
- [x] T017
- [x] T018
- [x] T019
- [x] T020
- [x] T021
- [x] T022
- [x] T023

**Checkpoint**: Run all US1 client, catalog, page, endpoint, SQLite, and schema tests. Confirm the page and JSON endpoint never issue feed requests during requests.

## Phase 4: User Story 3 - Keep Parking Available During Service Outages (P1)

**Goal**: Refresh in the background, retain last-good data, distinguish stale/unavailable/valid-empty states, and preserve the existing parking experience during failures.

**Independent Test**: Publish a successful snapshot, fail the next refresh, restart with persisted data, and verify stale fallback, no-snapshot messaging, structured logs, and unchanged parking behavior.

### Tests first

- [x] T024
- [x] T025
- [x] T026
- [x] T027
- [x] T028

### Implementation

- [x] T029
- [x] T030
- [x] T031
- [x] T032

**Checkpoint**: Run all US3 failure, concurrency, worker, persistence, logging, and full regression tests. Confirm the core parking experience remains available when the external feed fails.

## Phase 5: User Story 2 - Help Homeowners Understand Demand (P2)

**Goal**: Make persisted, privacy-safe neighborhood context available alongside the existing parking experience after restart without exposing private host data.

**Independent Test**: Load a persisted snapshot containing a homeowner's neighborhood and verify the same public fields are available from the page and JSON endpoint without provider calls or private host fields.

### Tests first

- [x] T033
- [x] T034

### Implementation

- [x] T035
- [x] T036

**Checkpoint**: Run US2 persistence, privacy, page, and JSON tests independently after the US3 foundation is present.

## Phase 6: Polish and Cross-Cutting Validation

- [x] T037
- [x] T038
- [x] T039
- [x] T040
- [x] T041
- [x] T042

## Phase 7: Convergence

- [x] T043 Move the Neighborhood Insights section below Available parking and retain the required responsive/accessibility markup per FR-007 (contradicts)
- [x] T044 Add Metro Biz Advisor attribution, Eastern-Time data timestamp, and one-decimal safety score formatting to the page projection per FR-008 (partial)
- [x] T045 Render the required `Last updated {date} ET` stale-data message using the retained snapshot timestamp per FR-012 (partial)
- [x] T046 Remove request-time neighborhood persistence loads and ensure the background worker performs startup loading so page, handler, and JSON reads remain memory-only per the plan and SC-002 (contradicts)
- [x] T047 Emit distinct structured RefreshAttempted, RefreshSucceeded, StaleDataRetained, DataUnavailable, and SnapshotSaveFailed lifecycle events using only the allowed safe fields per FR-016 (partial)
- [x] T048 Add deterministic MSTest coverage for worker startup ordering, request-time database isolation, exact page attribution/timestamp/formatting, stale messaging, and structured lifecycle logging per the plan and Constitution II-III (missing)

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
