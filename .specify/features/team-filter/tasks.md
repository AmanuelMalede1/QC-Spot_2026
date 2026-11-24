# Tasks: Filter Parking Spots by Team

**Input**: Design documents from `.specify/features/team-filter/`
**Branch**: `Filter-spots-by-team-bampohka`
**Feature**: Filter Parking Spots by Team

## Phase 1: Setup

**Purpose**: Establish the validation baseline without changing production behavior.

- [x] T001 Run the existing test suite with `dotnet test QC Spot.Tests/QC Spot.Tests.csproj` and record the baseline result before implementation.
- [x] T002 Run `dotnet build QC Spot.slnx` to confirm the .NET 10 solution baseline builds before implementation.

---

## Phase 2: Foundational

**Purpose**: Confirm the existing in-memory/domain seams that all story work will use.

- [x] T003 [P] Review `QC Spot/Models/HomeGame.cs`, `QC Spot/Services/IQcSpotMarketplace.cs`, and `QC Spot/Services/QcSpotMarketplace.cs` to preserve the existing `Team` enum values, open/upcoming predicates, and closest-first tie ordering.
- [x] T004 [P] Add baseline regression assertions in `QC Spot.Tests/Integration/OpenSpotsFeedTests.cs`, `QC Spot.Tests/Pages/IndexReservationTests.cs`, `QC Spot.Tests/Pages/IndexListingTests.cs`, and `QC Spot.Tests/Pages/IndexRatingTests.cs` for unchanged JSON feed, reservation, listing, and rating behavior; verify these tests pass before production changes.

---

## Phase 3: User Story 1 - Find parking for a selected team (Priority: P1)

**Goal**: Fans can select Bengals, Reds, or FC Cincinnati and see only matching open spots for upcoming home games, still sorted closest first.

**Independent Test**: Seed open listings for multiple teams at different distances, select each supported team through the page model, and verify that only matching upcoming-game listings appear in closest-first order; verify a team with no matches produces an empty filtered result.

### Tests first — must fail before implementation

- [x] T005 [US1] Add failing marketplace tests in `QC Spot.Tests/Pages/IndexAvailabilityTests.cs` for `GetOpenListings`/projection filtering by `Team.Bengals`, `Team.Reds`, and `Team.FcCincinnati`, including exclusion of completed games, open-listing eligibility, and preservation of `WalkingDistance` then `HomeGameId` ordering.
- [x] T006 [US1] Add failing home-page tests in `QC Spot.Tests/Pages/IndexAvailabilityTests.cs` that set the GET-bound team selection, call `IndexModel.OnGet`, and verify matching projections, no-match results, and the unchanged unfiltered upcoming-game collection.

### Implementation

- [x] T007 [US1] Add an optional `Team? team = null` parameter to `GetOpenListings` and the projection query in `QC Spot/Services/IQcSpotMarketplace.cs`, preserving parameterless source compatibility for existing callers.
- [x] T008 [US1] Implement the optional team predicate in `QC Spot/Services/QcSpotMarketplace.cs` while retaining the existing open/upcoming-game predicates and `WalkingDistance`/`HomeGameId` ordering.
- [x] T009 [US1] Add `[BindProperty(SupportsGet = true)] public Team? Team { get; set; }` to `QC Spot/Pages/Index.cshtml.cs`, normalize absent/unsupported filter input to All teams, and pass the normalized selection to the marketplace projection query without changing reservation, listing, rating, or upcoming-game operations.
- [x] T010 [US1] Run the focused availability tests in `QC Spot.Tests/Pages/IndexAvailabilityTests.cs` and confirm the tests added in T005-T006 pass.

---

## Phase 4: User Story 2 - View all available parking (Priority: P1)

**Goal**: All teams remains the default and continues to show every open spot closest first.

**Independent Test**: Load the page with no team query and with an empty/All teams selection, then verify every open listing appears in the existing order; switch from a team-filtered URL back to All teams and verify the full list returns.

### Tests first — must fail before UI implementation

- [x] T011 [US2] Add failing page-model regression assertions in `QC Spot.Tests/Pages/IndexAvailabilityTests.cs` for absent, empty, and unsupported team query values falling back to every open spot in closest-first order.
- [x] T012 [US2] Add a failing rendered-page-style test in `QC Spot.Tests/Integration/TeamFilterPageTests.cs` following `OpenSpotsFeedTests`: build the seeded catalog, in-memory store, and marketplace, set `IndexModel.Team` to a valid team with no matching open spots, call `OnGet`, and verify the page state supports displaying “No open spots for this team yet.” before implementing the filtered no-match message.

### Implementation

- [x] T013 [US2] Add the home-page GET filter form in `QC Spot/Pages/Index.cshtml` above the “Available parking, closest first” heading, with a visible label and options All teams, Bengals, Reds, and FC Cincinnati rendered from the existing `Team` enum/display naming.
- [x] T014 [US2] Preserve the existing all-team empty-state message and add the friendly filtered no-match message in `QC Spot/Pages/Index.cshtml` only when a valid non-null team selection has zero open spots.
- [x] T015 [US2] Run the focused availability tests and verify the All teams/default behavior remains green after adding the selector and empty states.

---

## Phase 5: User Story 3 - Keep and use the selected filter on mobile (Priority: P2)

**Goal**: A selected team remains represented in the URL after GET navigation/reload and the selector is labeled, native, and touch-usable on Android and iOS phone layouts.

**Independent Test**: Verify the generated page markup contains a labeled native select with all four choices above the parking list, then open a valid team URL and confirm the page model and selected option retain that value after reload.

### Tests first — must fail before markup implementation

- [x] T016 [US3] Add failing markup assertions in `QC Spot.Tests/Integration/ResponsivePageTests.cs` for a visible team-filter label, native select control, all required option labels, GET submission, placement before the available-parking list, and existing responsive/accessibility semantics.
- [x] T017 [US3] Add failing page-model/query-state assertions in `QC Spot.Tests/Pages/IndexAvailabilityTests.cs` for a valid team value supplied through GET binding remaining selected when the page reloads with the same query value.
- [x] T018 [US3] Add a failing integration-style test in `QC Spot.Tests/Integration/TeamFilterPageTests.cs` following `OpenSpotsFeedTests`: build the seeded catalog, in-memory store, and marketplace; set `IndexModel.Team` as the query string would for `/?team=Reds`, `/?team=Bengals`, and `/?team=FcCincinnati`; call `OnGet`, create a fresh `IndexModel` with the same selection and call `OnGet` again for reload behavior, and use `Lakers` as an invalid value to verify case-insensitive valid enum values, selected state, and filtered/All teams results before implementing the page contract.

### Implementation

- [x] T019 [US3] Update `QC Spot/Pages/Index.cshtml` to submit the selector with GET query parameter `team`, use existing responsive form classes, and render `FC Cincinnati` while binding the enum value `Team.FcCincinnati`; valid query values are exactly `Bengals`, `Reds`, and `FcCincinnati`, case-insensitively.
- [x] T020 [US3] Ensure `QC Spot/Pages/Index.cshtml.cs` leaves valid bound team values available to the view after `LoadPage` and safely clears/normalizes unsupported query input without exposing a validation error.
- [x] T021 [US3] Run the responsive markup, page query-state, and integration-style tests and manually verify the selector in Chrome DevTools device mode for a representative Pixel 7 Android profile and iPhone 14 profile without horizontal scrolling or overlapping controls.

---

## Phase 6: User Story 4 - Continue using unaffected features (Priority: P2)

**Goal**: The team filter affects only the home-page available-parking list; existing games, forms, and JSON feed remain unchanged.

**Independent Test**: Run the existing upcoming-game, reservation, listing, rating, and JSON feed tests after filtering changes and verify all remain green with the feed still using its parameterless unfiltered marketplace call.

### Regression verification

- [x] T022 [US4] Run the regression assertions from T004 against `/OpenSpots` and confirm the parameterless marketplace call retains the same unfiltered privacy-safe projection behavior.
- [x] T023 [US4] Run the regression assertions from T004 for `QC Spot.Tests/Pages/IndexReservationTests.cs`, `QC Spot.Tests/Pages/IndexListingTests.cs`, and `QC Spot.Tests/Pages/IndexRatingTests.cs` to verify the filter does not change reservation, listing, or rating outcomes.

### Verification

- [x] T024 [US4] Run the full `QC Spot.Tests/QC Spot.Tests.csproj` suite and confirm upcoming-game, reservation, listing, rating, and JSON feed tests pass without modifying their existing behavior.

---

## Phase 7: Polish & Cross-Cutting Concerns

**Purpose**: Complete validation and review against the approved specification and constitution.

- [x] T025 Add or run a local test using `System.Diagnostics.Stopwatch` around the filtered `IndexModel.OnGet` call with the seeded catalog, in-memory store, and marketplace, and assert the elapsed time is under 3 seconds.
- [x] T026 Run `dotnet build QC Spot.slnx` and resolve any compilation or analyzer issues caused by the new optional marketplace signatures or page binding.
- [x] T027 Run the scenarios in `.specify/features/team-filter/quickstart.md`, including valid team URLs, All teams, no-match messaging, responsive markup, and unaffected feature flows.
- [x] T028 Review the changed implementation and tests against `.specify/memory/constitution.md`, `.specify/features/team-filter/spec.md`, and `.specify/features/team-filter/plan.md`; record any intentionally deferred risks in the implementation review.

---

## Dependencies & Execution Order

### Phase Dependencies

- **Phase 1 (Setup)**: No dependencies; establishes the baseline.
- **Phase 2 (Foundational)**: Depends on Phase 1; confirms existing seams and test fixtures.
- **Phase 3 (US1)**: Depends on Phase 2; implements the core service and page filtering after tests are written.
- **Phase 4 (US2)**: Depends on the shared filtering contract from Phase 3; adds default/all-team UI and empty-state behavior after fallback tests are written.
- **Phase 5 (US3)**: Depends on the page filter state from Phases 3-4; adds URL persistence and mobile markup after markup/query-state tests are written.
- **Phase 6 (US4)**: Depends on the marketplace signature and page changes; verifies unaffected contracts with regression tests before final validation.
- **Phase 7 (Polish)**: Depends on all desired user stories and regression tests being complete.

### User Story Dependencies

- **US1 (P1)**: Depends only on Foundational; delivers the MVP filtering behavior.
- **US2 (P1)**: Depends on US1’s optional query contract and page state; preserves the default/full-list experience.
- **US3 (P2)**: Depends on US1/US2 page state and selector behavior.
- **US4 (P2)**: Depends on the shared marketplace/page changes but validates independently through existing feature boundaries.

### Within Each User Story

- Write the story’s tests first and verify they fail for the missing behavior.
- Implement the smallest service/page/markup change needed to make those tests pass.
- Run the focused story tests before moving to the next story.
- Do not change unrelated handlers or the JSON feed contract.

---

## Parallel Opportunities

- T003 and T004 can proceed in parallel because T003 reviews the production/domain seams while T004 authors regression tests in separate test files.
- After Phase 2, T005 and T006 can be written in parallel because they target separate test concerns before production changes.
- T016 and T017 can be written in parallel because they target separate markup and page-model concerns before the UI implementation.
- T021 and T022 can be written in parallel because they target separate regression boundaries.
- T024 and T025 can run in parallel after implementation and focused tests are complete.

---

## Implementation Strategy

### MVP First (US1 + required default behavior)

1. Complete Phases 1-2 and record the baseline.
2. Write and fail T005-T006 before changing production code.
3. Complete T007-T010 for team-specific filtering and page loading.
4. Complete T011-T015 so All teams remains the usable default.
5. Stop and validate the MVP with focused tests and the closest-first/no-match scenarios.

### Incremental Delivery

1. Add URL-backed selector and mobile/accessibility validation through Phase 5.
2. Verify all unaffected features through Phase 6.
3. Run the full build, tests, and quickstart validation in Phase 7.

### Scope Guard

- Do not add storage, migrations, cookies, session state, browser storage, new dependencies, or a new team enum member.
- Do not change the JSON feed, reservation, listing, rating, or upcoming-games behavior.
- Keep all filter state in the GET query string and existing in-memory request/application state.

## Notes

- Every task uses the required checklist format: checkbox, sequential ID, optional `[P]`, required user-story label for story phases, and an explicit repository path.
- Tests are deliberately listed before the production tasks that implement the behavior they cover.
- The suggested MVP is User Stories 1 and 2: filtered results plus preserved All teams behavior.
