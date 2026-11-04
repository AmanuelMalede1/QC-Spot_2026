# Tasks: QC Spot Parking Marketplace

**Input**: `.specify/feature-spec.md`, `.specify/plan.md`, `.specify/data-model.md`,
`.specify/contracts/open-spots-feed.md`, `.specify/quickstart.md`, and
`.specify/memory/constitution.md`

**Implementation strategy**: Deliver the smallest independently testable marketplace in
priority order. Complete setup and foundational work first, then deliver the listing MVP
(US1), reservation and discovery (US2/US3), ratings (US4), and the developer feed (US5).
Tests are written before the corresponding implementation and every phase ends with its
independent acceptance checks.

## Phase 1: Setup

**Goal**: Prepare the existing .NET 10 Razor Pages solution and test structure without
changing user-facing behavior.

- [ ] T001 Confirm the existing `QC Spot/QC Spot.csproj` targets `net10.0` and retain nullable reference types and implicit usings
- [ ] T002 [P] Create the test project file at `QC Spot.Tests/QC Spot.Tests.csproj` targeting `net10.0` with the selected .NET test SDK and web test dependencies
- [ ] T003 [P] Add `QC Spot.Tests/QC Spot.Tests.csproj` to `QC Spot.slnx` and reference `QC Spot/QC Spot.csproj`
- [ ] T004 [P] Add test-project global usings and shared test fixture setup in `QC Spot.Tests/Usings.cs`
- [ ] T005 [P] Review `QC Spot/Pages/Shared/_Layout.cshtml` and `QC Spot/wwwroot/css/site.css` for reusable navigation, validation, Bootstrap, and responsive patterns
- [ ] T006 Run the baseline build and test commands documented in `.specify/quickstart.md` and record the initial result in `QC Spot.Tests/README.md`

## Phase 2: Foundational

**Goal**: Establish domain models, deterministic seed data, in-memory state, validation, and
shared service boundaries required by every user story.

- [ ] T007 Define the `HomeGame` model with supported team, event date, stadium, and completion behavior in `QC Spot/Models/HomeGame.cs`
- [ ] T008 [P] Define the `WeatherForecast` model and unavailable-state representation in `QC Spot/Models/WeatherForecast.cs`
- [ ] T009 [P] Define the `ParkingSpotListing` model with capacity, distance, price, game reference, and rating summary in `QC Spot/Models/ParkingSpotListing.cs`
- [ ] T010 [P] Define the `Reservation` model with private fan details, confirmed price snapshot, and rating state in `QC Spot/Models/Reservation.cs`
- [ ] T011 [P] Define the `Rating` model with one-to-five-star validation fields in `QC Spot/Models/Rating.cs`
- [ ] T012 Create model validation rules and shared validation constants for required values, positive capacity, non-negative distance, and two-decimal currency in `QC Spot/Models/ValidationRules.cs`
- [ ] T013 Define the public listing, game, weather, and rating-summary projection types that omit homeowner names, emails, and license plates in `QC Spot/Models/PublicSpotProjection.cs`
- [ ] T014 Define the in-memory state interface for games, listings, reservations, ratings, and atomic capacity operations in `QC Spot/Services/IQcSpotStore.cs`
- [ ] T015 Implement the process-scoped in-memory store with synchronized reservation capacity updates and rating uniqueness checks in `QC Spot/Services/InMemoryQcSpotStore.cs`
- [ ] T016 Define the game catalog and weather provider interfaces in `QC Spot/Services/IHomeGameCatalog.cs` and `QC Spot/Services/IWeatherForecastProvider.cs`
- [ ] T017 [P] Seed deterministic Bengals, Reds, and FC Cincinnati home games and weather data in `QC Spot/Services/SeededHomeGameCatalog.cs`
- [ ] T018 Define the marketplace service interface for listing, availability, reservation, rating, and public projection operations in `QC Spot/Services/IQcSpotMarketplace.cs`
- [ ] T019 Implement shared marketplace rules, distance ordering, upcoming-game filtering, and privacy-safe projections in `QC Spot/Services/QcSpotMarketplace.cs`
- [ ] T020 Register the singleton in-memory store, seeded catalog, weather provider, and marketplace service in `QC Spot/Program.cs`
- [ ] T021 [P] Add foundational model and store tests for validation, process-scoped state, rating uniqueness, and capacity invariants in `QC Spot.Tests/Services/InMemoryQcSpotStoreTests.cs`
- [ ] T022 [P] Add marketplace service tests for upcoming-game filtering, distance ordering, empty states, privacy projections, and unavailable weather in `QC Spot.Tests/Services/QcSpotMarketplaceTests.cs`
- [ ] T023 Run `dotnet build` and `dotnet test` for `QC Spot.slnx` after foundational services are implemented and resolve all failures before starting user-story work

## Phase 3: User Story 1 - List a Home Parking Spot (P1)

**Goal**: A homeowner can submit a valid listing for an upcoming supported game and see it
in the available-spots list.

**Independent test**: Submit valid homeowner, address, capacity, distance, game, and price
values on the home page; verify the listing appears. Submit invalid values; verify field
feedback and no stored listing.

- [ ] T024 [P] [US1] Write page-handler tests for valid listing creation and invalid listing validation in `QC Spot.Tests/Pages/IndexListingTests.cs`
- [ ] T025 [P] [US1] Create the homeowner listing input model with required fields and display validation metadata in `QC Spot/Pages/IndexListingInput.cs`
- [ ] T026 [US1] Add the listing form, labels, validation summaries, and success/error status region to `QC Spot/Pages/Index.cshtml`
- [ ] T027 [US1] Implement the home-page listing binding and POST handler using the marketplace service in `QC Spot/Pages/Index.cshtml.cs`
- [ ] T028 [US1] Render newly created and existing open listings with game, distance, price, capacity, weather, and rating summary in `QC Spot/Pages/Index.cshtml`
- [ ] T029 [P] [US1] Add responsive listing-form and listing-card styles with accessible focus and validation states in `QC Spot/wwwroot/css/site.css`
- [ ] T030 [US1] Run the US1 acceptance scenarios from `.specify/quickstart.md` and update `QC Spot.Tests/Pages/IndexListingTests.cs` for any discovered regression

## Phase 4: User Story 2 - Find and Reserve Parking (P1)

**Goal**: A fan can select an open spot, see its price before confirmation, submit reservation
information, and consume one available space without exceeding capacity.

**Independent test**: Create a listing, reserve it with valid fan details, verify the price
preview and capacity decrement, then attempt a full-listing and concurrent final-space
reservation.

- [ ] T031 [P] [US2] Write reservation service tests for price snapshots, invalid fan data, past games, full listings, and concurrent final-space attempts in `QC Spot.Tests/Services/ReservationTests.cs`
- [ ] T032 [P] [US2] Write home-page reservation handler tests for price preview, successful confirmation, and conflict messaging in `QC Spot.Tests/Pages/IndexReservationTests.cs`
- [ ] T033 [US2] Create the reservation input model with name, email, license plate, listing identifier, and confirmation state in `QC Spot/Pages/ReservationInput.cs`
- [ ] T034 [US2] Add reservation selection, price-before-confirmation display, fan fields, and confirmation controls to `QC Spot/Pages/Index.cshtml`
- [ ] T035 [US2] Implement reservation preview and confirmation handlers with anti-forgery validation and marketplace service calls in `QC Spot/Pages/Index.cshtml.cs`
- [ ] T036 [US2] Enforce atomic capacity consumption and confirmed-price storage in `QC Spot/Services/QcSpotMarketplace.cs`
- [ ] T037 [US2] Display reservation success, unavailable listing, expired game, and validation messages without private data leakage in `QC Spot/Pages/Index.cshtml`
- [ ] T038 [US2] Run the reservation acceptance scenarios and concurrency tests, then verify open capacity updates after refresh in `QC Spot.Tests/Pages/IndexReservationTests.cs`

## Phase 5: User Story 3 - View Upcoming Games and Availability (P1)

**Goal**: Fans can see supported upcoming home games and accurate open-space counts, with
all available spots ranked by walking distance.

**Independent test**: Seed multiple games and listings, verify game counts and distance order,
reserve a space, refresh, and verify the corresponding count decreases.

- [ ] T039 [P] [US3] Write page-model tests for upcoming-game display, per-game open counts, distance ordering, and past-game exclusion in `QC Spot.Tests/Pages/IndexAvailabilityTests.cs`
- [ ] T040 [US3] Add an upcoming-games section with team, date, and open-space count to `QC Spot/Pages/Index.cshtml`
- [ ] T041 [US3] Add deterministic marketplace queries for upcoming games and open capacity grouped by game in `QC Spot/Services/QcSpotMarketplace.cs`
- [ ] T042 [US3] Render distance-ranked open listings and informative no-games/no-spots empty states in `QC Spot/Pages/Index.cshtml`
- [ ] T043 [US3] Verify phone-width layout, accessible headings, labels, status messages, and no horizontal scrolling in `QC Spot.Tests/Pages/IndexAvailabilityTests.cs`
- [ ] T044 [US3] Run the US3 independent acceptance test and confirm counts reflect reservation state on a new request in `QC Spot.Tests/Pages/IndexAvailabilityTests.cs`

## Phase 6: User Story 4 - Rate Used Parking (P2)

**Goal**: A fan can rate a completed reservation from one to five stars once, and visitors
can see the updated average and count.

**Independent test**: Use a completed reservation, submit one valid rating, verify the average,
then reject a duplicate, pre-game, or unauthorized rating.

- [ ] T045 [P] [US4] Write rating service tests for one-to-five-star validation, completed-game eligibility, reservation verification, duplicate prevention, and average calculation in `QC Spot.Tests/Services/RatingTests.cs`
- [ ] T046 [P] [US4] Write rating page-handler tests for valid submission and rejection messages in `QC Spot.Tests/Pages/IndexRatingTests.cs`
- [ ] T047 [US4] Create the rating input model and private reservation-verification fields in `QC Spot/Pages/RatingInput.cs`
- [ ] T048 [US4] Add a post-game rating form and rating summary to the home page listing view in `QC Spot/Pages/Index.cshtml`
- [ ] T049 [US4] Implement rating submission handling and completed-reservation checks in `QC Spot/Pages/Index.cshtml.cs`
- [ ] T050 [US4] Implement average-rating and rating-count projection updates in `QC Spot/Services/QcSpotMarketplace.cs`
- [ ] T051 [US4] Run the US4 acceptance scenarios and verify a reservation can produce at most one rating in `QC Spot.Tests/Pages/IndexRatingTests.cs`

## Phase 7: User Story 5 - Consume the Open-Spots Feed (P3)

**Goal**: Developers can open a separate public JSON feed containing every currently open
spot, ordered by walking distance and excluding private reservation information.

**Independent test**: Request the feed with open spots, validate JSON shape and ordering,
fully reserve a spot, and verify it disappears; verify an empty collection response.

- [ ] T052 [P] [US5] Write JSON feed contract tests for status, content type, shape, ordering, empty results, full-listing exclusion, and private-field exclusion in `QC Spot.Tests/Integration/OpenSpotsFeedTests.cs`
- [ ] T053 [P] [US5] Create feed response DTOs matching `.specify/contracts/open-spots-feed.md` in `QC Spot/Models/OpenSpotsFeedResponse.cs`
- [ ] T054 [US5] Create the separate JSON Razor Page route and link target at `QC Spot/Pages/OpenSpots.cshtml`
- [ ] T055 [US5] Implement the JSON feed handler using privacy-safe marketplace projections at `QC Spot/Pages/OpenSpots.cshtml.cs`
- [ ] T056 [US5] Add a clearly labeled open-spots feed link to the shared navigation or home page in `QC Spot/Pages/Shared/_Layout.cshtml`
- [ ] T057 [US5] Verify feed output against the contract and run the complete feed integration tests in `QC Spot.Tests/Integration/OpenSpotsFeedTests.cs`

## Phase 8: Polish and Cross-Cutting Concerns

**Goal**: Apply constitution-required quality, observability, responsive UX, performance, and
deployment validation across all completed user stories.

- [ ] T058 [P] Add structured application logging for listing, reservation conflict, rating, and feed events without names, emails, license plates, tokens, or credentials in `QC Spot/Services/QcSpotMarketplace.cs`
- [ ] T059 [P] Add user-friendly error and unavailable-data handling for unexpected service failures in `QC Spot/Pages/Error.cshtml.cs` and `QC Spot/Pages/Shared/_ValidationScriptsPartial.cshtml`
- [ ] T060 [P] Review output encoding, anti-forgery coverage, input validation, and public DTO privacy in `QC Spot/Pages` and `QC Spot/Models`
- [ ] T061 [P] Optimize home-page projections to perform bounded in-memory work and one deterministic distance sort in `QC Spot/Services/QcSpotMarketplace.cs`
- [ ] T062 [P] Add responsive and accessibility regression checks for Android and iOS representative widths in `QC Spot.Tests/Integration/ResponsivePageTests.cs`
- [ ] T063 Run the complete validation guide in `.specify/quickstart.md` and record results in `QC Spot.Tests/README.md`
- [ ] T064 Run `dotnet build QC Spot.slnx` and `dotnet test QC Spot.slnx`, then fix all failures and warnings in `QC Spot.slnx` and affected project files
- [ ] T065 Verify Azure-compatible configuration and local Visual Studio 2026 startup without changing user-facing behavior in `QC Spot/Program.cs` and `QC Spot/appsettings.json`
- [ ] T066 Review the final change set against `.specify/memory/constitution.md` and document any approved exception or deferred risk in `.specify/quickstart.md`

## Dependencies and Execution Order

### Phase dependencies

- **Phase 1 Setup**: No dependencies; can start immediately.
- **Phase 2 Foundational**: Depends on Phase 1 and blocks all user stories.
- **Phase 3 US1**: Depends on Phase 2; delivers the homeowner listing MVP.
- **Phase 4 US2**: Depends on Phase 2 and the listing models/services from US1; adds reservation behavior.
- **Phase 5 US3**: Depends on Phase 2 and integrates the listing/reservation state from US1 and US2.
- **Phase 6 US4**: Depends on confirmed reservations from US2 and completed games from the foundation.
- **Phase 7 US5**: Depends on the public projections from Phase 2 and availability state from US1/US2.
- **Phase 8 Polish**: Depends on all desired user stories being complete.

### User story completion order

`US1 → US2 → US3 → US4 → US5`

US1 is the recommended MVP. US2 and US3 form the minimum fan reservation experience. US4
and US5 can be delivered incrementally after the core marketplace is usable.

## Parallel execution opportunities

### Setup and foundation

- T002, T003, T004, and T005 can run in parallel after the existing solution is confirmed.
- T008–T011 and T017 can run in parallel once the model namespace is established.
- T021 and T022 can run in parallel after the shared interfaces are defined.

### User stories

- US1: T024, T025, and T029 can run in parallel; T026–T028 depend on the input model and service contract.
- US2: T031, T032, and T033 can run in parallel; T034–T037 depend on their contracts.
- US3: T039 and T040 can run in parallel; T041–T044 depend on the availability query shape.
- US4: T045, T046, and T047 can run in parallel; T048–T050 depend on the rating contract.
- US5: T052, T053, and T054 can run in parallel; T055–T057 depend on the feed DTO and route.
- Polish: T058–T062 can run in parallel after the affected user stories are stable.

## Implementation strategy

1. Complete Setup and Foundational phases, including failing tests for shared domain rules.
2. Deliver US1 and validate the homeowner listing MVP independently.
3. Add US2 and US3, then validate the full discover-and-reserve journey.
4. Add US4 ratings and US5 JSON feed as independently testable increments.
5. Complete Polish, run the quickstart guide, build, and the full test suite before release.

## Task format validation

All implementation tasks use the required format: `- [ ] [TaskID] [P?] [Story?] description`
with sequential IDs, explicit story labels for story phases, `[P]` only for independent work,
and a repository-relative file path in every task description.
