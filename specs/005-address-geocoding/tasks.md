# Tasks: Address Geocoding for Driveway Listings

**Input**: Design documents from `specs/005-address-geocoding/`
**Prerequisites**: `plan.md`, `research.md`, `data-model.md`, `contracts/census-geocoder.md`, `quickstart.md`

## Phase 1: Setup

- [ ] T001 [P] Add address-geocoder configuration defaults for the Census endpoint (`https://geocoding.geo.census.gov/geocoder`) and a 4-second timeout (`TimeoutSeconds: 4`) in `QC Spot/appsettings.json` and `QC Spot/appsettings.Development.json` without including secrets or homeowner data.
- [ ] T002 [P] Confirm no project-file or package-reference changes are needed (SDK-style projects include new `.cs` files automatically); do not add package references.
- [ ] T003 [P] Record the fixed Fountain Square reference-point policy, ten-mile boundary, and privacy-safe logging rule in `specs/005-address-geocoding/research.md` and `specs/005-address-geocoding/quickstart.md`.

## Phase 2: Foundational

- [ ] T004 [P] Add nullable `Latitude`, nullable `Longitude`, and nullable `MatchedAddress` properties to `QC Spot/Models/ParkingSpotListing.cs`, preserving the existing homeowner-entered `Address` and `WalkingDistance` properties.
- [ ] T005 [P] Add the geocode result states and typed result contract for Found, NotFound, OutsideArea, and Unavailable outcomes under `QC Spot/Models/Geocoding/`.
- [ ] T006 [P] Add the `IAddressGeocoder` abstraction and geocoder options contract under `QC Spot/Services/` with configurable base URL and timeout settings; keep the interface replaceable by deterministic test doubles.
- [ ] T007 [P] Add fixed Fountain Square coordinates and a Haversine distance helper under `QC Spot/Services/DistanceCalculator.cs`, returning miles and treating exactly 10 miles as inside the service area.
- [ ] T008 Add the nullable location-column EF Core mapping to `QC Spot/Data/QcSpotDbContext.cs`, preserving existing required columns, precision, indexes, and legacy-row compatibility.
- [ ] T009 Generate an additive EF Core migration under `QC Spot/Data/Migrations/` for the listing latitude, longitude, and matched-address columns; verify existing rows remain valid with null location fields.
- [ ] T010 Add deterministic distance, model, and persistence mapping tests in `QC Spot.Tests/Services/DistanceCalculatorTests.cs` and `QC Spot.Tests/Integration/ListingGeocodingTests.cs` before dependent user-story implementation.

## Phase 3: User Story 1 - Save a Listing with Coordinates (Priority: P1)

**Goal**: A valid address is geocoded, shown in standardized form, measured against Fountain Square, and saved with coordinates without replacing the typed address.

**Independent Test**: Use a fake geocoder returning a known Cincinnati match, submit the listing handler, and verify the saved listing contains the original address, matched address, coordinates, and calculated miles.

### Tests first

- [ ] T011 [P] [US1] Add a fake-geocoder success test in `QC Spot.Tests/Services/CensusGeocoderTests.cs` that verifies the first `addressMatches` item maps `matchedAddress`, `coordinates.y`, and `coordinates.x` correctly.
- [ ] T012 [P] [US1] Add a listing-handler success test in `QC Spot.Tests/Pages/IndexListingTests.cs` that posts an address, spaces, price, and upcoming game through `OnPostList`, then asserts the listing is saved with the original address, matched address, latitude, longitude, and calculated miles.
- [ ] T013 [P] [US1] Add a multiple-match test in `QC Spot.Tests/Services/CensusGeocoderTests.cs` confirming only `result.addressMatches[0]` is used.

### Implementation

- [ ] T014 [US1] Implement Census request construction and JSON parsing in `QC Spot/Services/CensusGeocoder.cs` using URL-encoded address, `benchmark=Public_AR_Current`, and `format=json`; never log the address, matched address, query URL, or raw response.
- [ ] T015 [US1] Register geocoder options, the configured `HttpClient`, and `IAddressGeocoder` implementation in `QC Spot/Program.cs` with the configured timeout and existing handler lifetime conventions.
- [ ] T016 [US1] Update `QC Spot/Pages/IndexListingInput.cs` to stop asking the homeowner for manual walking distance while retaining existing name, address, spaces, game, and price validation rules.
- [ ] T017 [US1] Extend the listing creation boundary in `QC Spot/Services/IQcSpotMarketplace.cs` and `QC Spot/Services/QcSpotMarketplace.cs` to accept resolved matched address, latitude, longitude, and calculated distance while preserving all existing listing, reservation, rating, team-filter, and feed behavior.
- [ ] T018 [US1] Update `QC Spot/Pages/Index.cshtml.cs` to geocode only during `OnPostList`, calculate distance from the fixed Fountain Square point, preserve the typed address, expose the matched address confirmation, and call marketplace creation only after a successful in-area result.
- [ ] T019 [US1] Update `QC Spot/Pages/Index.cshtml` to remove manual-distance entry, retain responsive listing validation, and show the matched address and calculated distance after successful processing without changing unrelated forms or team-filter markup.
- [ ] T020 [US1] Run the US1 page, service, and integration tests and verify valid listings persist through both `InMemoryQcSpotStore` and `SqlQcSpotStore` with location fields.

## Phase 4: User Story 2 - Reject Unresolvable and Out-of-Area Addresses (Priority: P1)

**Goal**: Invalid, unmatched, and out-of-area addresses show actionable messages and never create listings.

**Independent Test**: Use deterministic geocoder outcomes for empty matches, invalid/empty input, and a point beyond ten miles; assert the exact message and zero persisted listings.

### Tests first

- [ ] T021 [P] [US2] Add no-match and empty-address tests in `QC Spot.Tests/Pages/IndexListingTests.cs` asserting `We couldn't find that address` and no persistence for a no-match result, and asserting `Enter your street address` with no geocoder call for empty and whitespace-only input (e.g. `"   "`).
- [ ] T022 [P] [US2] Add the ten-mile boundary tests in `QC Spot.Tests/Services/DistanceCalculatorTests.cs` and `QC Spot.Tests/Pages/IndexListingTests.cs` asserting a point at or within 10 miles is accepted and a point beyond 10 miles shows `QC Spot only lists driveways in the Cincinnati area` without persistence.
- [ ] T023 [P] [US2] Add invalid-coordinate and malformed-response tests in `QC Spot.Tests/Services/CensusGeocoderTests.cs` asserting the outcome is unavailable and no invalid location reaches marketplace persistence.

### Implementation

- [ ] T024 [US2] Implement empty-match, invalid-coordinate, and out-of-area result handling in `QC Spot/Services/CensusGeocoder.cs` and `QC Spot/Services/DistanceCalculator.cs` without logging address values.
- [ ] T025 [US2] Implement exact page-facing error messages and no-save branches in `QC Spot/Pages/Index.cshtml.cs`, keeping homeowner name, address, spaces, price, and game values available after failure.
- [ ] T026 [US2] Add matched-address confirmation and no-match/out-of-area validation summaries in `QC Spot/Pages/Index.cshtml` while preserving existing accessibility and responsive semantics.
- [ ] T027 [US2] Run the US2 failure tests and verify no listing is added for every rejection outcome in both isolated in-memory and EF-backed integration fixtures.

## Phase 5: User Story 3 - Fail Safely When the Geocoder Is Unavailable (Priority: P2)

**Goal**: Timeout, HTTP, and unreadable-response failures keep form values, show the retry message, avoid persistence, and protect address privacy.

**Independent Test**: Substitute a fake geocoder or HTTP handler for timeout, non-success, and malformed responses; assert the retry message, retained form values, no listing, and no address-bearing log entry.

### Tests first

- [ ] T028 [P] [US3] Add timeout and non-success HTTP tests in `QC Spot.Tests/Services/CensusGeocoderTests.cs` using a deterministic delaying handler to prove the configured 4-second timeout maps to Unavailable, asserting bounded failure classification and no address-bearing logs.
- [ ] T029 [P] [US3] Add page failure-flow tests in `QC Spot.Tests/Pages/IndexListingTests.cs` asserting `We couldn't check your address right now. Please try again.`, preserved other form values, and zero listings.
- [ ] T030 [P] [US3] Add privacy regression tests in `QC Spot.Tests/Integration/ListingGeocodingTests.cs` using a unique homeowner address and captured logs to assert the typed address, matched address, and geocoder URL never occur in log messages.

### Implementation

- [ ] T031 [US3] Implement bounded timeout, non-success response handling, malformed JSON handling, and safe failure logging in `QC Spot/Services/CensusGeocoder.cs` without including sensitive request data.
- [ ] T032 [US3] Implement unavailable-result handling and form-state preservation in `QC Spot/Pages/Index.cshtml.cs` without changing reservation, rating, team-filter, upcoming-game, or JSON-feed operations.
- [ ] T033 [US3] Run the US3 tests with deterministic handlers and verify no live Census call is required by the test suite.

## Phase 6: Regression and Integration Validation

- [ ] T034 [P] Run existing reservation and rating tests in `QC Spot.Tests/Pages/IndexReservationTests.cs` and `QC Spot.Tests/Pages/IndexRatingTests.cs` to confirm unchanged behavior.
- [ ] T035 [P] Run team-filter and JSON-feed tests in `QC Spot.Tests/Pages/IndexAvailabilityTests.cs` and `QC Spot.Tests/Integration/OpenSpotsFeedTests.cs` to confirm parameterless projections remain unchanged.
- [ ] T036 [P] Run schedule, weather, and responsive page tests in `QC Spot.Tests/Integration/` to confirm unrelated page behavior and accessibility remain unchanged.
- [ ] T042 [P] Add README acceptance tests in `QC Spot.Tests/Pages/IndexListingGeocodingAcceptanceTests.cs` for README Requirement 104.0 example 5.1 ("412 Elm St, Cincinnati, OH 45220", 2 spaces, $30, Bengals game → saved with geocoder coordinates and shown under the host's listings) and example 5.2 ("123 Nowhere Rd" no match → "We couldn't find that address", nothing saved), using a fake `IAddressGeocoder` (SC-003).
- [ ] T043 [P] Add legacy-compatibility tests in `QC Spot.Tests/Services/SqlQcSpotStoreTests.cs` and `QC Spot.Tests/Services/InMemoryQcSpotStoreTests.cs` confirming a listing with null `Latitude`, `Longitude`, and `MatchedAddress` still loads, appears on the home page and open-spots feed, and can be reserved; and that existing listing validation messages are unchanged.
- [ ] T044 [US1] Add a success-message test in `QC Spot.Tests/Pages/IndexListingTests.cs` asserting `TempData["Success"]` after `OnPostListAsync` includes the matched address (FR-013).
- [ ] T037 Run the complete `QC Spot.Tests/QC Spot.Tests.csproj` suite and resolve failures without weakening existing assertions or changing out-of-scope behavior.

## Phase 7: Polish and Cross-Cutting Validation

- [ ] T038 Run `dotnet ef migrations list` and `dotnet build "QC Spot.slnx"`; verify the additive migration and Azure SQL model compile without warnings caused by this feature.
- [ ] T039 Run every scenario in `specs/005-address-geocoding/quickstart.md`, including valid, no-match, outside-area, unavailable-service, privacy, and regression flows.
- [ ] T040 Review implementation and tests against `specs/005-address-geocoding/spec.md`, `specs/005-address-geocoding/plan.md`, `.specify/memory/constitution.md`, and `specs/005-address-geocoding/contracts/census-geocoder.md`; record any intentionally deferred risks in the review.
- [ ] T041 Run `dotnet test "QC Spot.slnx"` and confirm all tests pass on .NET 10 before reporting completion.

## Dependencies and Execution Order

### Phase Dependencies

- **Phase 1 (Setup)**: No dependencies; establishes configuration and documentation prerequisites.
- **Phase 2 (Foundational)**: Depends on Setup; blocks all user stories because models, contracts, distance policy, and persistence shape are shared.
- **Phase 3 (US1)**: Depends on Foundational; delivers the MVP successful listing flow.
- **Phase 4 (US2)**: Depends on US1's geocoder result contract and page orchestration; adds rejection paths.
- **Phase 5 (US3)**: Depends on the geocoder adapter and page failure flow; adds resilience and privacy validation.
- **Phase 6 (Regression)**: Depends on US1–US3 implementation.
- **Phase 7 (Polish)**: Depends on all preceding phases.

### User Story Dependencies

- **US1 (P1)**: Foundational only; independently delivers successful geocoded listings.
- **US2 (P1)**: Foundational plus US1 geocode result handling; independently validates rejection outcomes.
- **US3 (P2)**: Foundational plus US1 page orchestration; independently validates external-service failures and privacy.

### Parallel Opportunities

- T001–T003 can run in parallel because they touch independent configuration/documentation concerns.
- T004–T007 can run in parallel; T008–T010 can begin after the model shape is agreed.
- T011–T013 can run in parallel before US1 implementation.
- T021–T023 can run in parallel before US2 implementation.
- T028–T030 can run in parallel before US3 implementation.
- T034–T036 can run in parallel after feature implementation.

## Implementation Strategy

### MVP First

1. Complete Setup and Foundational phases.
2. Write and fail US1 tests before implementation.
3. Implement and validate successful geocoded listing creation.
4. Stop and validate the MVP independently.
5. Add US2 rejection behavior, then US3 resilience/privacy behavior.

### Incremental Delivery

1. Establish typed geocoder, distance policy, and nullable persistence fields.
2. Deliver successful geocoded listing creation.
3. Add no-match and out-of-area rejection.
4. Add timeout, malformed-response, form-preservation, and privacy guarantees.
5. Run full regression, migration, build, and test validation.

### Scope Guard

- Do not add a new package or project.
- Do not replace the existing EF Core/Azure SQL or in-memory store architecture.
- Do not change reservation, rating, team-filter, schedule, weather, or JSON-feed behavior.
- Do not log homeowner addresses, matched addresses, address-bearing URLs, or raw geocoder responses.
- Do not begin source-code implementation until `speckit.implement` is explicitly issued.
