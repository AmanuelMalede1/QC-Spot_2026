# Tasks: Real Cincinnati Home Game Schedules

**Input**: Design documents from `/specs/003-game-schedules/`
**Prerequisites**: `plan.md`, `research.md`, `data-model.md`, `contracts/schedule-feed.md`, `quickstart.md`
**Tests**: Required by the project constitution; test tasks precede their related implementation tasks.

## Phase 1: Setup

- [ ] T001 Add typed configuration placeholders and provider refresh options to `QC Spot/appsettings.json` without storing secrets
- [x] T002 [P] Register named `HttpClient` instances, schedule services, and the hosted refresh worker in `QC Spot/Program.cs`
- [x] T003 [P] Add deterministic schedule-fixture helpers and HTTP handler test infrastructure in `QC Spot.Tests/Services/ScheduleTestSupport.cs`
- [x] T004 [P] Add a fixed Eastern Time-aware clock/test seam for strict `Start > now` filtering, Reds date-window boundaries, stale-data age, and refresh-limit tests in `QC Spot/Services` and `QC Spot.Tests/Services`

## Phase 2: Foundational Infrastructure

**Purpose**: Establish the normalized model, persistence boundary, and unchanged catalog contract before user-story work.

- [ ] T005 [P] [US1] Write failing model tests for required opponent, source identity, venue, start-time, active/inactive status, stale provider metadata, and stable-ID fields in `QC Spot.Tests/Services/HomeGameModelTests.cs`
- [x] T006 [P] [US2] Write failing deterministic identity tests for provider-qualified MLB and ESPN source keys in `QC Spot.Tests/Services/HomeGameIdentityTests.cs`
- [x] T007 [P] [US3] Write failing catalog read tests proving `GetGames()` performs no HTTP work and can return retained records in `QC Spot.Tests/Services/HomeGameCatalogTests.cs`
- [x] T008 Add normalized provider identity, opponent, and source metadata to the game domain model in `QC Spot/Models/HomeGame.cs` while preserving `IHomeGameCatalog` method signatures
- [x] T009 Add persisted schedule snapshot and provider refresh-state entities in `QC Spot/Models` with active/inactive status, last-updated timestamps, stale metadata, unique `(Source, SourceGameId)`, and upcoming-read indexes
- [x] T010 Add schedule snapshot sets and EF Core mappings to `QC Spot/Data/QcSpotDbContext.cs`, preserving existing listing/reservation/rating mappings
- [x] T011 Add the EF Core migration for schedule snapshots and refresh state in `QC Spot/Data/Migrations/`
- [x] T012 Add an isolated catalog persistence test using the existing SQLite test dependency in `QC Spot.Tests/Services/PersistedHomeGameCatalogTests.cs`
- [x] T013 Implement the catalog repository/read model so reads are synchronous, concurrency-safe, and independent of provider HTTP calls in `QC Spot/Services/PersistedHomeGameCatalog.cs`
- [x] T014 Preserve lookup of existing parking-listing game IDs during catalog replacement; retain seeded IDs, never hard-delete referenced games, and document/cover the legacy seeded-ID state in `QC Spot.Tests/Services/LegacyGameReferenceTests.cs`

## Phase 3: User Story 1 - View Upcoming Cincinnati Home Games (Priority: P1)

**Goal**: Show only upcoming Cincinnati home games with team, opponent, Eastern Time, and stadium.

**Independent Test**: Supply deterministic MLB and ESPN fixtures and confirm the catalog/page projection contains only valid upcoming home games with all required display fields.

### Tests for User Story 1

- [x] T015 [P] [US1] Add failing Reds parser tests for Eastern Time date-window construction, `dates[].games[]`, exact Great American Ball Park filtering, exactly two competitors with one Reds team, `gamePk`, `gameDate`, malformed-record skipping, and opponent extraction in `QC Spot.Tests/Services/MlbRedsScheduleClientTests.cs`
- [x] T016 [P] [US1] Add failing Bengals parser tests for ESPN `events[]`, exactly two competitors with Cincinnati home, `id`, `date`, venue, malformed-record skipping, and opponent extraction in `QC Spot.Tests/Services/EspnScheduleClientTests.cs`
- [x] T017 [P] [US1] Add failing FC Cincinnati parser tests for ESPN event normalization, exactly two competitors with Cincinnati home, malformed-record skipping, and opponent extraction in `QC Spot.Tests/Services/EspnScheduleClientTests.cs`
- [ ] T018 [P] [US1] Add failing upcoming-filter tests for strict `Start > now`, Eastern Time daylight-saving boundaries, and inclusive 60-day Reds date-window boundaries in `QC Spot.Tests/Services/UpcomingHomeGameFilterTests.cs`
- [x] T019 [P] [US1] Add failing page-handler tests proving the home page reads persisted snapshots without initiating feed requests and exposes opponent, Eastern Time, venue, home/away status, stale label, and the specified semantic game-card content in `QC Spot.Tests/Pages/IndexGameScheduleTests.cs`

### Implementation for User Story 1

- [x] T020 [P] [US1] Implement the Reds feed client and strict response parser in `QC Spot/Services/MlbRedsScheduleClient.cs`
- [x] T021 [P] [US1] Implement the shared ESPN feed client/parser for Bengals and FC Cincinnati response shapes in `QC Spot/Services/EspnScheduleClient.cs`
- [x] T022 [US1] Implement provider-specific home-game normalization with exactly-two-competitor validation, Cincinnati-team identification, opponent selection, and malformed-record logging in `QC Spot/Services/ScheduleNormalizer.cs`
- [x] T023 [US1] Implement Eastern Time date-window calculation, UTC storage, strict `Start > now` filtering, Eastern Time presentation, and the `Sat, Apr 4 · 7:10 PM ET` format in `QC Spot/Services/HomeGameTimeFormatter.cs` and the page projection path
- [x] T024 [US1] Implement background refresh orchestration with persisted snapshots, provider last-updated metadata, no page-request execution, and a per-provider 15-minute refresh limit in `QC Spot/Services/HomeGameRefreshWorker.cs`
- [x] T025 [US1] Replace seeded catalog registration with the normalized catalog while retaining `IHomeGameCatalog` and existing marketplace dependencies in `QC Spot/Program.cs`
- [x] T026 [US1] Update semantic home page game cards to show team, opponent, Eastern Time, venue, home/away status, stale labels, and 375px-usable responsive layout while preserving established Razor Pages UX in `QC Spot/Pages/Index.cshtml`
- [x] T027 [US1] Update existing page/marketplace test fixtures to provide normalized games and verify all current parking flows still compile against `IHomeGameCatalog` in `QC Spot.Tests/Pages` and `QC Spot.Tests/Services`

## Phase 4: User Story 2 - Preserve Game Identity for Parking Listings (Priority: P1)

**Goal**: Keep each provider event's application ID stable across refreshes and application restarts without collisions.

**Independent Test**: Normalize identical provider fixtures in separate catalog instances and verify equal IDs, distinct cross-provider IDs, and successful saved-listing resolution.

### Tests for User Story 2

- [x] T028 [P] [US2] Add failing repeated-refresh/upsert tests proving provider event IDs preserve internal game IDs while venue, start time, home/away status, and other provider values update in `QC Spot.Tests/Services/HomeGameIdentityTests.cs`
- [x] T029 [P] [US2] Add failing cross-provider collision tests for equal textual/numeric source keys in `QC Spot.Tests/Services/HomeGameIdentityTests.cs`
- [x] T030 [P] [US2] Add failing restart/persistence tests proving saved `ParkingSpotListing.HomeGameId` resolves after a new catalog instance in `QC Spot.Tests/Services/LegacyGameReferenceTests.cs`

### Implementation for User Story 2

- [x] T031 [US2] Implement provider-qualified deterministic GUID generation and source-key normalization in `QC Spot/Services/HomeGameIdentity.cs`
- [x] T032 [US2] Implement idempotent upsert by provider event ID, preservation of internal game IDs, soft-deactivation of missing/canceled games, and retention of inactive historical rows needed by listings in `QC Spot/Services/PersistedHomeGameCatalog.cs`
- [x] T033 [US2] Update SQL and in-memory store game lookup paths to resolve persisted normalized games without changing `IQcSpotStore` or `IHomeGameCatalog` contracts in `QC Spot/Services/SqlQcSpotStore.cs` and `QC Spot/Services/InMemoryQcSpotStore.cs`
- [x] T034 [US2] Update reservation, cancellation, rating, and listing regression fixtures for stable normalized game IDs in `QC Spot.Tests/Services` and `QC Spot.Tests/Pages`

## Phase 5: User Story 3 - Continue Serving Available Schedules (Priority: P1)

**Goal**: Keep the page available when one or more providers fail and retain the last successful provider snapshot.

**Independent Test**: Fail one provider, return valid data from another, and confirm the page/catalog retains the failed provider's last successful upcoming records without exposing diagnostics.

### Tests for User Story 3

- [x] T035 [P] [US3] Add failing provider-isolation tests proving one timeout, non-2xx response, or schema-invalid response does not discard other providers' successful data in `QC Spot.Tests/Services/HomeGameRefreshWorkerTests.cs`
- [x] T036 [P] [US3] Add failing retained-snapshot tests proving a failed refresh leaves the prior provider snapshot active while a valid schema-conforming empty response replaces that provider's active snapshot in `QC Spot.Tests/Services/PersistedHomeGameCatalogTests.cs`
- [ ] T037 [P] [US3] Add failing page-availability tests proving no provider failure details, URLs, or stack traces appear in the page and stale labels/last-updated values remain user-safe in `QC Spot.Tests/Pages/IndexGameScheduleTests.cs`
- [x] T038 [P] [US3] Add failing cancellation, 10-second timeout, one-retry, and 15-minute per-provider refresh-limit tests in `QC Spot.Tests/Services/HomeGameRefreshWorkerTests.cs`

### Implementation for User Story 3

- [x] T039 [US3] Implement independent provider refresh execution with cancellation, 10-second timeout, one retry, 15-minute per-provider refresh limit, and structured failure logging in `QC Spot/Services/HomeGameRefreshWorker.cs`
- [x] T040 [US3] Preserve each provider's last successful snapshot on failed refreshes, replace only the successful provider snapshot for valid empty responses, and soft-deactivate missing/canceled games without hard deletion in `QC Spot/Services/PersistedHomeGameCatalog.cs`
- [ ] T041 [US3] Add visitor-safe empty/partial schedule messaging, per-provider last-updated timestamps, and stale labels for results older than 24 hours without exposing provider diagnostics in `QC Spot/Pages/Index.cshtml` and `QC Spot/Pages/Index.cshtml.cs`
- [x] T042 [US3] Add refresh-state diagnostics with credentials, tokens, raw payloads, and unnecessary personal data excluded from logs in `QC Spot/Services`

## Phase 6: Polish and Cross-Cutting Validation

- [ ] T043 [P] Add contract coverage for all three documented provider response shapes and missing-field behavior in `QC Spot.Tests/Integration/ScheduleFeedContractTests.cs`
- [ ] T044 [P] Add Razor Page integration coverage for game-card content, Eastern Time formatting, and no-feed-call page requests in `QC Spot.Tests/Integration/HomeGameSchedulePageTests.cs`
- [ ] T045 [P] Review Azure SQL migration and deployment configuration for schedule-table permissions and CI/CD compatibility in `QC Spot/Data/Migrations` and `.github/workflows/`
- [x] T046 Run the complete MSTest suite and build validation; resolve regressions in existing parking, reservation, rating, sorting, and weather flows in `QC Spot.Tests/` and the solution root
- [ ] T047 Run the `quickstart.md` verification checklist with deterministic fixtures and record any intentionally deferred risks in `specs/003-game-schedules/quickstart.md`
- [x] T048 Review the 38-item requirements-quality checklist and update specification gaps before implementation is considered complete in `specs/003-game-schedules/checklists/quality.md`

---

## Dependencies and Execution Order

### Phase Dependencies

- **Phase 1 (Setup)**: No dependencies; establishes configuration and test seams.
- **Phase 2 (Foundational)**: Depends on Phase 1; blocks all user-story implementation.
- **Phase 3 (US1)**: Depends on Phase 2; delivers the MVP schedule display.
- **Phase 4 (US2)**: Depends on Phase 2 and integrates with the catalog created in US1; its identity tests can begin after foundational test helpers exist.
- **Phase 5 (US3)**: Depends on Phase 2 and the refresh/catalog boundaries from US1; it completes outage retention behavior.
- **Phase 6 (Polish)**: Depends on all required user stories.

### User Story Dependencies

- **US1 (P1)**: Depends on foundational model, persistence, and catalog boundaries.
- **US2 (P1)**: Depends on the foundational persistence boundary; integrates with US1's normalized records.
- **US3 (P1)**: Depends on the refresh boundary introduced for US1 and persistence behavior validated by US2.

### Parallel Opportunities

- T002–T004 can run in parallel after setup decisions are accepted.
- T005–T007 can run in parallel because they target separate contract tests.
- T015–T019 can run in parallel because they target separate provider, filtering, and page boundaries.
- T020 and T021 can run in parallel; T022 depends on both parsers.
- T028–T030 can run in parallel; T031–T032 follow the identity tests.
- T035–T038 can run in parallel; T039–T042 follow the failure-contract tests.
- T043–T045 can run in parallel after the user stories are integrated.

## Implementation Strategy

### MVP First

1. Complete Phase 1 and Phase 2.
2. Complete US1 tests and implementation.
3. Validate that the home page reads cached/normalized games and never calls feeds during page loading.
4. Complete US2 stable identity and saved-listing regression coverage.
5. Complete US3 outage retention and visitor-safe failure behavior.
6. Run Phase 6 validation before deployment.

### Test-First Delivery

For each story, write the marked failing tests first, implement the smallest behavior needed to pass them, then run the story-specific tests before proceeding. No task should mark a story complete while its relevant tests are skipped or failing.

## Implementation Status (2026-11-27)

39 of 48 tasks complete. Build: 0 warnings, 0 errors. Tests: 105 passed, 0 failed, 0 skipped.

**Actual file locations** (consolidated from the planned file names above):

- MLB and ESPN clients, parsing, schema checks, cancel/postpone handling, Eastern Time formatting: `QC Spot/Services/ScheduleFeedClients.cs` (planned as `MlbRedsScheduleClient.cs`, `EspnScheduleClient.cs`, `ScheduleNormalizer.cs`, `HomeGameTimeFormatter.cs`)
- Persisted catalog, upsert, soft-deactivation, retry, failure logging: `QC Spot/Services/ScheduleHomeGameCatalog.cs` (planned as `PersistedHomeGameCatalog.cs`)
- Tests: `ScheduleFeedClientTests.cs`, `ScheduleFeedSchemaAndStatusTests.cs`, `ScheduleHomeGameCatalogTests.cs`, `ScheduleCatalogResilienceTests.cs`, `ScheduleTimeFormatTests.cs`, `HomeGameIdentityTests.cs`, `Pages/IndexGameScheduleTests.cs`

**Still open**:

- T001: provider URLs and timeouts are set in `Program.cs`, not in `appsettings.json`
- T005: no dedicated model test file; model fields are covered indirectly by catalog tests
- T018: daylight-saving display is tested; the exact `Start == now` boundary is not
- T037, T041: no test that the page hides provider error details; no empty or partial schedule message for visitors
- T043, T044: no contract or integration test project coverage (markup is checked by file-content tests only)
- T045: Azure SQL migration and deployment permissions not reviewed
- T047: `quickstart.md` verification not run

## Phase 7: Convergence

The following work remains traceable to the approved specification and plan after the current implementation pass. Existing tasks are intentionally preserved unchanged; these remediation tasks are appended for the next implementation pass.

- [ ] T049 [US1] Add explicit upcoming-game boundary tests for strict `Start > now`, Eastern Time daylight-saving transitions, and inclusive Reds 60-day request-window dates; verify the catalog/page projection excludes past and exactly-now games.
- [ ] T050 [US1] Add explicit model-contract tests for opponent, provider/source identity, venue, start time, active/inactive state, stale metadata, and stable identifiers.
- [ ] T051 [US3] Add visitor-safe page tests and presentation behavior for empty and partial provider snapshots, stale/last-updated labels, and absence of provider URLs, exception text, stack traces, credentials, or raw payloads.
- [ ] T052 [P] Add provider contract integration tests covering Reds, Bengals, and FC Cincinnati response shapes, omitted required fields, omitted venue fallback, invalid schema responses, and malformed individual records.
- [ ] T053 Add typed non-secret schedule configuration placeholders and document the production refresh/connection-string configuration in `QC Spot/appsettings.json` and the deployment configuration.
- [ ] T054 Review the generated Azure SQL migration, startup migration path, required schedule-table permissions, and CI/CD deployment compatibility; add deterministic migration validation coverage where applicable.
- [ ] T055 Run the `specs/003-game-schedules/quickstart.md` verification checklist with deterministic fixtures and record any intentionally deferred risks or environment-dependent checks in that document.
- [ ] T056 Add a Razor Page integration test that verifies rendered semantic game-card HTML, exact Eastern Time formatting, venue/opponent content, stale labeling, responsive-safe classes, and zero provider calls during a page request.
