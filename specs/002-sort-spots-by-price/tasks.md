# Tasks: Sort Parking Spots by Price

**Input**: Design documents from `specs/002-sort-spots-by-price/`

**Prerequisites**: `spec.md`, `plan.md`, `research.md`, `data-model.md`, `quickstart.md`, and `checklists/sorting-ux.md`

**Implementation strategy**: Deliver the smallest service-owned sorting change in user-story order. Preserve the existing parameterless marketplace projection for the feed, write all behavior tests before the implementation they cover, and finish with browser and full-suite validation.

## Phase 1: Setup

**Purpose**: Confirm the existing .NET 10 Razor Pages and MSTest boundaries before feature work.

- [X] T001 [P] Confirm `QC Spot/QC Spot.csproj` targets `net10.0` and `QC Spot.Tests/QC Spot.Tests.csproj` remains the MSTest project with the existing project reference.
- [X] T002 [P] Review `QC Spot/Pages/OpenSpots.cshtml.cs` and `QC Spot.Tests/Integration/OpenSpotsFeedTests.cs` to record the parameterless `GetOpenSpotProjections()` feed boundary that must remain unchanged.
- [X] T003 [P] Review `QC Spot/Models/PublicSpotProjection.cs`, `QC Spot/Models/HomeGame.cs`, and `QC Spot/Models/ParkingSpotListing.cs` to confirm the existing price, walking-distance, game-start, and listing-ID data needed by the ordering rules.

---

## Phase 2: Foundational

**Purpose**: Establish shared implementation constraints before user-story work.

- [X] T004 Confirm the implementation will add no package, persistence, team-filtering, or feed-query dependency and will use the existing in-memory store and MSTest fixtures described in `specs/002-sort-spots-by-price/plan.md`.
- [X] T005 Confirm all feature tests use isolated deterministic fixtures and that each new behavior test is written and made to fail before its covered implementation task begins; the unchanged feed check is the documented baseline-regression exception.

**Checkpoint**: Existing project boundaries and test-first constraints are confirmed; user-story work can begin.

---

## Phase 3: User Story 1 - Sort Available Spots (Priority: P1) 🎯 MVP

**Goal**: Fans can choose distance, price-ascending, or price-descending ordering from the home page, with deterministic tie-breakers.

**Independent Test**: Create open spots with different prices, distances, game start times, and IDs; verify the service and home-page requirements describe all three orders and the labeled GET form applies the selected order without JavaScript.

### Tests for User Story 1

> **Write these tests FIRST and ensure they FAIL before the covered implementation tasks.**

- [X] T006 [P] [US1] Write and run failing service tests in `QC Spot.Tests/Services/QcSpotMarketplaceSortingTests.cs` for `Distance`, `PriceLowToHigh`, and `PriceHighToLow`, including price → walking distance → game start time → listing ID tie-breakers in both price directions.
- [X] T007 [P] [US1] Write and run failing Razor Page tests in `QC Spot.Tests/Pages/IndexAvailabilityTests.cs` that verify valid, missing, and unknown `sort` query values normalize to the corresponding service sort order and that the page receives service-sorted projections.

### Implementation for User Story 1

- [X] T008 [P] [US1] Add `SpotSortOrder` in `QC Spot/Services/SpotSortOrder.cs` with `Distance`, `PriceLowToHigh`, and `PriceHighToLow` values.
- [X] T009 [US1] Add `GetOpenSpotProjections(SpotSortOrder sortOrder)` to `QC Spot/Services/IQcSpotMarketplace.cs` while leaving the existing parameterless method declaration unchanged.
- [X] T010 [US1] Implement the overload in `QC Spot/Services/QcSpotMarketplace.cs` with price direction and the deterministic price → walking distance → game start time → listing ID ordering; keep `GetOpenSpotProjections()` closest-first for the feed.
- [X] T011 [US1] Update `QC Spot/Pages/Index.cshtml.cs` to read and normalize the `sort` query value, fall back to `Distance`, and pass the enum to the marketplace overload.
- [X] T012 [US1] Update `QC Spot/Pages/Index.cshtml` with a GET form, labeled select, three visible options, selected-state rendering, and a labeled Apply button that requires no JavaScript; include keyboard navigation checks in the manual validation task.

**Checkpoint**: US1 has service-owned ordering and a no-JavaScript home-page sort control.

---

## Phase 4: User Story 2 - Preserve Default, Fallback, and Reservation State (Priority: P1)

**Goal**: Missing or unknown values use distance ordering, and a fan's selected sort survives reservation submission.

**Independent Test**: Request the page without a sort and with an unknown sort, then submit a reservation after choosing a price order and verify the selected order remains represented.

### Tests for User Story 2

> **Write these tests FIRST and ensure they FAIL before the covered implementation tasks.**

- [X] T013 [P] [US2] Write and run a failing page-model test in `QC Spot.Tests/Pages/IndexAvailabilityTests.cs` proving unavailable and fully reserved spots remain hidden and the empty state is unchanged under `distance`, `price-asc`, `price-desc`, missing, and unknown sort values.
- [X] T014 [P] [US2] Write and run a failing reservation page-handler test in `QC Spot.Tests/Pages/IndexReservationTests.cs` proving that a valid reservation submitted with a selected sort keeps that sort on the returned page.
- [X] T015 [P] [US2] Write and run a failing pre-existing-defect regression test in `QC Spot.Tests/Pages/IndexListingTests.cs` proving `OnPostList` still succeeds when `ModelState` contains errors only for `Rating.*` and `Reservation.*` keys.

### Implementation for User Story 2

- [X] T016 [US2] Fix the pre-existing binding defect in `QC Spot/Pages/Index.cshtml.cs` by adding `[BindProperty]` to `Listing`, `Reservation`, and `Rating`, and make each POST handler validate only its own input keys.
- [X] T017 [US2] Update each reserve form in `QC Spot/Pages/Index.cshtml` to carry the current canonical sort value in a hidden `sort` field so reservation POSTs preserve the selected ordering.

**Checkpoint**: Default, invalid-input fallback, query-string persistence, and reservation sort retention are independently covered.

---

## Phase 5: User Story 3 - Preserve the Open-Spots Feed Contract (Priority: P1)

**Goal**: The public JSON feed remains closest-first and ignores any sort query value.

**Independent Test**: Compare home-page price ordering with `/open-spots.json` ordering using the same open spots and request the feed with a sort query value; the feed remains closest-first.

### Tests for User Story 3

> **Write this regression guard before final validation. It is expected to pass immediately because the parameterless feed contract must remain unchanged.**

- [X] T018 [P] [US3] Write and run a baseline regression guard in `QC Spot.Tests/Integration/OpenSpotsFeedTests.cs` that supplies an ignored sort query value while asserting `/open-spots.json` remains closest-first and its existing projection contract is unchanged; this test is expected to pass immediately.

### Implementation for User Story 3

- [X] T019 [US3] Preserve `QC Spot/Pages/OpenSpots.cshtml.cs` as a parameterless `GetOpenSpotProjections()` caller; do not add sort binding or feed sorting, and verify the new overload cannot alter this path.

**Checkpoint**: US3 confirms that the feed is independent of home-page sorting.

---

## Phase 6: Polish & Validation

**Purpose**: Validate requirements across the browser, accessibility path, documentation, and complete solution.

- [ ] T020 [P] Perform the manual browser check from `specs/002-sort-spots-by-price/quickstart.md`: select each option, press Apply, confirm `sort=distance`, `sort=price-asc`, and `sort=price-desc`, verify keyboard navigation does not reload before Apply, confirm the labeled controls work without JavaScript, reload each URL, and open a copied URL for each sort.
- [ ] T021 [P] Perform the pre-submit reservation browser check: after selecting a price order, inspect every reserve form and confirm it contains the current sort in a hidden `sort` field.
- [ ] T022 [P] Perform the post-submit reservation browser check: submit a valid reservation after selecting a price order and confirm the returned page keeps the selected order.
- [ ] T023 [P] Review `specs/002-sort-spots-by-price/spec.md`, `plan.md`, `data-model.md`, `quickstart.md`, and `checklists/sorting-ux.md` for consistency with the remediated task boundaries; record any deferred risk without changing the requirements artifacts.
- [X] T024 Run `dotnet build "QC Spot.slnx"` and require a successful solution build with no compilation errors.
- [X] T025 Run `dotnet test "QC Spot.slnx"` after T024 and require the complete MSTest suite to pass with no skipped feature tests.

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies; T001-T003 can run in parallel.
- **Foundational (Phase 2)**: Depends on Setup; T004-T005 can run in parallel after the setup review.
- **US1 (Phase 3)**: Depends on Foundational; T006-T007 must be written and failing before T008-T012.
- **US2 (Phase 4)**: Depends on the US1 service contract and page surface; T013-T015 must be written and failing before T016-T017.
- **US3 (Phase 5)**: Depends on the unchanged parameterless feed boundary; T018 is a baseline regression guard expected to pass immediately, followed by T019 preservation review.
- **Polish/Validation (Phase 6)**: Depends on all user-story tasks; T024 must complete before T025.

### User Story Completion Order

`US1 → US2 → US3 → Polish/Validation`

### Parallel Execution Examples

```text
# After setup and foundational review:
T006 (service tests) || T007 (page-model tests)

# After US1 tests fail:
T008 (enum) || T009 (interface overload)
T010 (service overload) → T011 (page normalization) → T012 (home-page form)

# For US2:
T013 (availability/empty-state test) || T014 (reservation retention test) || T015 (binding defect test)
T016 (binding fix) → T017 (hidden reservation sort)

# Final validation:
T020 (browser sort/reload/share check) || T021 (pre-submit hidden-field check) || T022 (post-submit retention check) || T023 (artifact review)
T024 (full build) → T025 (full test run)
```

## Implementation Strategy

1. Confirm existing boundaries without changing the feed contract.
2. Write focused failing tests for each implementable user-story behavior before implementation; treat the unchanged feed check as a baseline regression guard expected to pass immediately.
3. Implement the marketplace enum and overload first, then connect page query normalization and forms.
4. Preserve the parameterless feed path and add regression coverage before final validation.
5. Validate both automated behavior and the no-JavaScript browser flow.
