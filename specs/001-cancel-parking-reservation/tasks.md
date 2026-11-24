# Tasks: Cancel Parking Reservation

**Input**: Design documents from `specs/001-cancel-parking-reservation/`

**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/cancellation-form.md`

**Tests**: Included as required by the approved plan, project constitution, and user request.

**Organization**: Tasks are grouped by the three prioritized user stories in `spec.md`. Keep edits to `Index.cshtml` and `QcSpotMarketplace.cs` narrowly scoped; do not refactor or overwrite teammate changes in shared files.

## Format: `[ID] [P?] [Story?] Description`

- **[P]**: Tasks can proceed in parallel because they touch different files and have no unfinished dependencies.
- **[Story]**: Story label maps to the user stories in `spec.md`.
- Every task names the file or project path to change or validate.

## Phase 1: Setup

**Purpose**: Verify the existing app and test project are ready; do not scaffold a new project or add packages.

- [x] T001 Run the existing baseline tests with `dotnet test "QC Spot.Tests/QC Spot.Tests.csproj"` and confirm the .NET 10 app/test project paths in `QC Spot/QC Spot.csproj` and `QC Spot.Tests/QC Spot.Tests.csproj`.

## Phase 2: Foundational

**Purpose**: No new foundational infrastructure is needed. The existing in-memory store, marketplace interfaces, Razor Pages home page, and MSTest project are the shared foundation.

**Checkpoint**: Begin story work after the existing baseline is understood; do not add a persistence system, account system, or new package.

## Phase 3: User Story 1 - Cancel My Reservation (Priority: P1) 🎯 MVP

**Goal**: A fan can cancel their own active reservation before its game starts using the confirmation ID and booking email, and capacity is restored once.

**Independent Test**: Create a listing and reservation for an upcoming game, cancel using the matching confirmation ID/email, verify the reservation is canceled and exactly one space is restored. Verify wrong email and a game at/past start are rejected without changing capacity.

### Tests for User Story 1

> Write these tests first and confirm they fail for the missing feature before implementing cancellation.

- [x] T002 [P] [US1] Add service tests `SuccessfulCancellationRestoresSpaceCount`, `CancellationWithWrongEmailRejected`, `UnknownReservationIdRejected`, `AlreadyCanceledReservationRejectedWithoutRestoringCapacityAgain`, and `CancellationAfterGameStartRejected` in `QC Spot.Tests/Services/ReservationTests.cs`; assert rejected attempts leave reservation state and available capacity unchanged.
- [x] T003 [P] [US1] Add page-handler tests in `QC Spot.Tests/Pages/IndexCancellationTests.cs` proving each handler reads only its own form prefix and a successful cancellation submitted through `IndexModel` with the real `QcSpotMarketplace` and `InMemoryQcSpotStore` displays confirmation and restores exactly one space.

### Implementation for User Story 1

- [x] T004 [US1] Add the planned `IsCanceled` state, defaulting to `false`, to `Reservation` in `QC Spot/Models/Reservation.cs`.
- [x] T005 [US1] Add the cancellation operation contract to `IQcSpotStore` in `QC Spot/Services/IQcSpotStore.cs` and `IQcSpotMarketplace` in `QC Spot/Services/IQcSpotMarketplace.cs`, accepting reservation ID and booking email and returning a success result with an error on rejection.
- [x] T006 [US1] Implement atomic cancellation in `InMemoryQcSpotStore.TryCancel` in `QC Spot/Services/InMemoryQcSpotStore.cs`: under the existing lock, require an existing active reservation, matching trimmed email without case sensitivity, and an associated game whose start is in the future; then mark it canceled and decrement `ReservedSpaces` exactly once.
- [x] T007 [US1] Implement the marketplace cancellation method in `QC Spot/Services/QcSpotMarketplace.cs` by forwarding to the store and returning the store's friendly error without logging confirmation ID or booking email; limit edits to this method and required interface integration.
- [x] T008 [US1] Add a cancellation input model with required confirmation ID and booking email in `QC Spot/Pages/CancellationInput.cs`, following the existing page input-model validation conventions.
- [x] T009 [US1] Add the cancellation handler and explicitly bind only its input prefix with `TryUpdateModelAsync` in `QC Spot/Pages/Index.cshtml.cs`; update the reservation handler to bind only `Reservation` the same way, following PR #6's `ClearOtherFormState(activePrefix)` pattern only as needed and leaving unrelated handlers unchanged.
- [x] T010 [US1] Update `QC Spot/Pages/Index.cshtml` to display the confirmation ID after a successful reservation and add a labeled cancellation form for confirmation ID and booking email; use existing validation-summary and success-message patterns, preserving teammate filtering/sorting markup.

**Checkpoint**: A fan can complete a valid cancellation from the home page and see one restored space; existing reservation submission binds only reservation fields.

## Phase 4: User Story 2 - Handle Invalid Cancellation (Priority: P2)

**Goal**: Missing, previously canceled, or unauthorized reservations produce friendly feedback without crashing or changing capacity.

**Independent Test**: Submit an unknown ID and a previously canceled ID through the cancellation form; verify actionable error feedback, no unhandled error, and no additional capacity restoration.

### Tests for User Story 2

- [x] T011 [P] [US2] Add page-handler rejection tests in `QC Spot.Tests/Pages/IndexCancellationTests.cs` for wrong email, unknown ID, already-canceled ID, and a game at/past start; assert each returns the page with friendly model feedback rather than throwing.

### Implementation for User Story 2

- [x] T012 [US2] Ensure the cancellation handler in `QC Spot/Pages/Index.cshtml.cs` adds friendly marketplace rejection messages to ModelState and reloads home-page data; verify the existing validation summary in `QC Spot/Pages/Index.cshtml` displays them without exposing implementation details or changing reservation/listing state.

**Checkpoint**: All invalid and repeat cancellation attempts fail safely and provide friendly user-facing feedback.

## Phase 5: User Story 3 - See Released Capacity (Priority: P2)

**Goal**: Canceled capacity appears in open spots and the existing JSON feed while existing sorting and team filtering remain intact.

**Independent Test**: Cancel a reservation, then verify the open spot projection and `/OpenSpots` JSON response show matching restored capacity; confirm existing distance sorting and team filtering tests remain green.

### Tests for User Story 3

- [x] T013 [P] [US3] Add a cancellation scenario to `QC Spot.Tests/Integration/OpenSpotsFeedTests.cs` that reserves and cancels a space, requests the existing JSON feed, and asserts the spot is present with the restored space count and unchanged response shape.

### Verification for User Story 3

- [ ] T014 [US3] Run `QC Spot.Tests/Pages/IndexAvailabilityTests.cs` and the team-filtering tests present after PR #6 integration; verify cancellation has not changed ordering or team-filter results and do not edit teammate-owned filtering code.

**Checkpoint**: The open-spots page and JSON feed consistently expose released capacity and preserve existing filtering and ordering behavior.

## Phase 6: Polish & Cross-Cutting Concerns

**Purpose**: Validate the complete feature and its documented manual flow.

- [x] T015 Run `dotnet test "QC Spot.Tests/QC Spot.Tests.csproj"` and `dotnet build "QC Spot/QC Spot.csproj"`; resolve feature-related failures without refactoring unrelated code.
- [ ] T016 Follow the manual validation steps in `specs/001-cancel-parking-reservation/quickstart.md`; measure the interval from cancellation-form submission until the confirmation or friendly error becomes visible, verify it is within 2 seconds under normal service conditions, and confirm no confirmation ID, booking email, or license plate is added to logs.
- [x] T017 Add a page-handler regression test in `QC Spot.Tests/Pages/IndexListingTests.cs` proving posted listing values create a listing while malformed values from reservation and cancellation forms are ignored; update `OnPostList` in `QC Spot/Pages/Index.cshtml.cs` to bind only the `Listing` prefix with `TryUpdateModelAsync`.
- [x] T018 Add a regression test in `QC Spot.Tests/Pages/IndexListingTests.cs` proving the cancellation confirmation ID is empty by default; make `Cancellation.ReservationId` nullable in `QC Spot/Pages/CancellationInput.cs` and preserve required-field validation in `QC Spot/Pages/Index.cshtml.cs`.

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No feature dependency; baseline test result must be known before implementation.
- **Foundational (Phase 2)**: No additional work; existing app and test infrastructure satisfy the prerequisite.
- **User Story 1 (Phase 3)**: Starts after setup; establishes reservation state, atomic cancellation, and the page flow.
- **User Story 2 (Phase 4)**: Depends on the cancellation operation and page handler from US1; adds validation of invalid/repeated request feedback.
- **User Story 3 (Phase 5)**: Depends on US1's capacity restoration; verifies existing projections/feed and filtering/order regressions.
- **Polish (Phase 6)**: Depends on all selected stories.

### User Story Dependencies

- **US1 (P1)**: Can start after baseline setup. Delivers the primary cancel flow and ownership/cutoff validation.
- **US2 (P2)**: Depends on US1's cancellation operation so its unknown/repeated and friendly-error cases can be tested end to end.
- **US3 (P2)**: Depends on US1 restoring capacity; the existing feed and filtering implementations remain unchanged.

### Within Each User Story

- Write and run tests before implementation.
- Add the reservation state before the store transition; update interface contracts before implementations.
- Complete store/marketplace behavior before the Razor Page handler and form.
- Do not parallelize tasks that edit the same file.

## Parallel Opportunities

- T002 service tests and T003 page-binding tests can be authored in parallel because they use separate test files.
- After US1, T011 page rejection tests and T013 feed regression tests can proceed in parallel because they use separate test files.
- Do not parallelize changes to `Index.cshtml` or `QcSpotMarketplace.cs` with teammate work on those shared files.

## Parallel Example: User Story 1

```text
Task T002: Add service cancellation tests in QC Spot.Tests/Services/ReservationTests.cs
Task T003: Add page form-binding tests in QC Spot.Tests/Pages/IndexCancellationTests.cs
```

## Parallel Example: User Stories 2 and 3

After User Story 1 is complete, these independent test additions can proceed together:

```text
Task T011: Add cancellation rejection page tests in QC Spot.Tests/Pages/IndexCancellationTests.cs
Task T013: Add cancellation feed regression test in QC Spot.Tests/Integration/OpenSpotsFeedTests.cs
```

Within User Story 2, complete T011 before T012. Within User Story 3, complete T013 before running T014.

## Implementation Strategy

### MVP First (User Story 1)

1. Run the existing test baseline.
2. Write the US1 service, form-binding, and successful page-handler integration tests and observe their expected failures.
3. Implement reservation state, store/marketplace cancellation, the bound page handler, confirmation ID display, and cancel form.
4. Validate the successful page-handler-to-marketplace-to-store cancellation, wrong-email rejection, and game-start cutoff independently.

### Incremental Delivery

1. Complete US1 for the valid owner cancellation flow.
2. Complete US2 for friendly invalid/repeated request handling.
3. Complete US3 for JSON-feed and existing sorting/team-filtering regression coverage.
4. Run the full tests/build and quickstart validation.

## Notes

- [P] tasks use different files and have no dependency on unfinished work.
- Every implementation task is limited to this feature and its listed file path.
- The cancellation operation must preserve canceled reservation records so a retry can be rejected without restoring capacity twice.
- Do not incorporate unrelated PR #6 changes; use only the form-specific `TryUpdateModelAsync` approach and minimal model-state cleanup needed by the reservation/cancel handlers.
