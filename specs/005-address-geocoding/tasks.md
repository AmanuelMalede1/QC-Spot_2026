# Tasks: Address Geocoding for Driveway Listings

**Input**: Design documents from `specs/005-address-geocoding/`
**Prerequisites**: `plan.md`, `research.md`, `data-model.md`, `contracts/census-geocoder.md`, `quickstart.md`

## Phase 1: Setup

- [x] T001 [P] Add address-geocoder configuration defaults for the Census endpoint (`https://geocoding.geo.census.gov/geocoder`) and a 4-second timeout (`TimeoutSeconds: 4`) in `QC Spot/appsettings.json` and `QC Spot/appsettings.Development.json` without including secrets or homeowner data.
- [x] T002 [P] Confirm no project-file or package-reference changes are needed (SDK-style projects include new `.cs` files automatically); do not add package references.
- [x] T003 [P] Record the fixed Fountain Square reference-point policy, ten-mile boundary, and privacy-safe logging rule in `specs/005-address-geocoding/research.md` and `specs/005-address-geocoding/quickstart.md`.

## Phase 2: Foundational

- [x] T004 [P] Add nullable `Latitude`, nullable `Longitude`, and nullable `MatchedAddress` properties to `QC Spot/Models/ParkingSpotListing.cs`, preserving the existing homeowner-entered `Address` and `WalkingDistance` properties.
- [x] T005 [P] Add the geocode result states and typed result contract for Found, NotFound, OutsideArea, and Unavailable outcomes under `QC Spot/Models/Geocoding/`.
- [x] T006 [P] Add the `IAddressGeocoder` abstraction and geocoder options contract under `QC Spot/Services/` with configurable base URL and timeout settings; keep the interface replaceable by deterministic test doubles.
- [x] T007 [P] Add fixed Fountain Square coordinates and a Haversine distance helper under `QC Spot/Services/DistanceCalculator.cs`, returning miles and treating exactly 10 miles as inside the service area.
- [x] T008 Add the nullable location-column EF Core mapping to `QC Spot/Data/QcSpotDbContext.cs`, preserving existing required columns, precision, indexes, and legacy-row compatibility.
- [x] T009 Generate an additive EF Core migration under `QC Spot/Data/Migrations/` for the listing latitude, longitude, and matched-address columns; verify existing rows remain valid with null location fields.
- [x] T010 Add deterministic distance, model, and persistence mapping tests in `QC Spot.Tests/Services/DistanceCalculatorTests.cs` and `QC Spot.Tests/Integration/ListingGeocodingTests.cs` before dependent user-story implementation.

## Phase 3: User Story 1 - Save a Listing with Coordinates (Priority: P1)

**Goal**: A valid address is geocoded, shown in standardized form, measured against Fountain Square, and saved with coordinates without replacing the typed address.

**Independent Test**: Use a fake geocoder returning a known Cincinnati match, submit the listing handler, and verify the saved listing contains the original address, matched address, coordinates, and calculated miles.

### Tests first

- [x] T011 [P] [US1] Add a fake-geocoder success test in `QC Spot.Tests/Services/CensusGeocoderTests.cs` that verifies the first `addressMatches` item maps `matchedAddress`, `coordinates.y`, and `coordinates.x` correctly.
- [x] T012 [P] [US1] Add a listing-handler success test in `QC Spot.Tests/Pages/IndexListingTests.cs` that posts an address, spaces, price, and upcoming game through `OnPostList`, then asserts the listing is saved with the original address, matched address, latitude, longitude, and calculated miles.
- [x] T013 [P] [US1] Add a multiple-match test in `QC Spot.Tests/Services/CensusGeocoderTests.cs` confirming only `result.addressMatches[0]` is used.

### Implementation

- [x] T014 [US1] Implement Census request construction and JSON parsing in `QC Spot/Services/CensusGeocoder.cs` using URL-encoded address, `benchmark=Public_AR_Current`, and `format=json`; never log the address, matched address, query URL, or raw response.
- [x] T015 [US1] Register geocoder options, the configured `HttpClient`, and `IAddressGeocoder` implementation in `QC Spot/Program.cs` with the configured timeout and existing handler lifetime conventions.
- [x] T016 [US1] Update `QC Spot/Pages/IndexListingInput.cs` to stop asking the homeowner for manual walking distance while retaining existing name, address, spaces, game, and price validation rules.
- [x] T017 [US1] Extend the listing creation boundary in `QC Spot/Services/IQcSpotMarketplace.cs` and `QC Spot/Services/QcSpotMarketplace.cs` to accept resolved matched address, latitude, longitude, and calculated distance while preserving all existing listing, reservation, rating, team-filter, and feed behavior.
- [x] T018 [US1] Update `QC Spot/Pages/Index.cshtml.cs` to geocode only during `OnPostList`, calculate distance from the fixed Fountain Square point, preserve the typed address, expose the matched address confirmation, and call marketplace creation only after a successful in-area result.
- [x] T019 [US1] Update `QC Spot/Pages/Index.cshtml` to remove manual-distance entry, retain responsive listing validation, and show the matched address and calculated distance after successful processing without changing unrelated forms or team-filter markup.
- [x] T020 [US1] Run the US1 page, service, and integration tests and verify valid listings persist through both `InMemoryQcSpotStore` and `SqlQcSpotStore` with location fields.

## Phase 4: User Story 2 - Reject Unresolvable and Out-of-Area Addresses (Priority: P1)

**Goal**: Invalid, unmatched, and out-of-area addresses show actionable messages and never create listings.

**Independent Test**: Use deterministic geocoder outcomes for empty matches, invalid/empty input, and a point beyond ten miles; assert the exact message and zero persisted listings.

### Tests first

- [x] T021 [P] [US2] Add no-match and empty-address tests in `QC Spot.Tests/Pages/IndexListingTests.cs` asserting `We couldn't find that address` and no persistence for a no-match result, and asserting `Enter your street address` with no geocoder call for empty and whitespace-only input (e.g. `"   "`).
- [x] T022 [P] [US2] Add the ten-mile boundary tests in `QC Spot.Tests/Services/DistanceCalculatorTests.cs` and `QC Spot.Tests/Pages/IndexListingTests.cs` asserting a point at or within 10 miles is accepted and a point beyond 10 miles shows `QC Spot only lists driveways in the Cincinnati area` without persistence.
- [x] T023 [P] [US2] Add invalid-coordinate and malformed-response tests in `QC Spot.Tests/Services/CensusGeocoderTests.cs` asserting the outcome is unavailable and no invalid location reaches marketplace persistence.

### Implementation

- [x] T024 [US2] Implement empty-match, invalid-coordinate, and out-of-area result handling in `QC Spot/Services/CensusGeocoder.cs` and `QC Spot/Services/DistanceCalculator.cs` without logging address values.
- [x] T025 [US2] Implement exact page-facing error messages and no-save branches in `QC Spot/Pages/Index.cshtml.cs`, keeping homeowner name, address, spaces, price, and game values available after failure.
- [x] T026 [US2] Add matched-address confirmation and no-match/out-of-area validation summaries in `QC Spot/Pages/Index.cshtml` while preserving existing accessibility and responsive semantics.
- [x] T027 [US2] Run the US2 failure tests and verify no listing is added for every rejection outcome in both isolated in-memory and EF-backed integration fixtures.

## Phase 5: User Story 3 - Fail Safely When the Geocoder Is Unavailable (Priority: P2)

**Goal**: Timeout, HTTP, and unreadable-response failures keep form values, show the retry message, avoid persistence, and protect address privacy.

**Independent Test**: Substitute a fake geocoder or HTTP handler for timeout, non-success, and malformed responses; assert the retry message, retained form values, no listing, and no address-bearing log entry.

### Tests first

- [x] T028 [P] [US3] Add timeout and non-success HTTP tests in `QC Spot.Tests/Services/CensusGeocoderTests.cs` using a deterministic delaying handler to prove the configured 4-second timeout maps to Unavailable, asserting bounded failure classification and no address-bearing logs.
- [x] T029 [P] [US3] Add page failure-flow tests in `QC Spot.Tests/Pages/IndexListingTests.cs` asserting `We couldn't check your address right now. Please try again.`, preserved other form values, and zero listings.
- [x] T030 [P] [US3] Add privacy regression tests in `QC Spot.Tests/Integration/ListingGeocodingTests.cs` using a unique homeowner address and captured logs to assert the typed address, matched address, and geocoder URL never occur in log messages.

### Implementation

- [x] T031 [US3] Implement bounded timeout, non-success response handling, malformed JSON handling, and safe failure logging in `QC Spot/Services/CensusGeocoder.cs` without including sensitive request data.
- [x] T032 [US3] Implement unavailable-result handling and form-state preservation in `QC Spot/Pages/Index.cshtml.cs` without changing reservation, rating, team-filter, upcoming-game, or JSON-feed operations.
- [x] T033 [US3] Run the US3 tests with deterministic handlers and verify no live Census call is required by the test suite.

## Phase 6: Regression and Integration Validation

- [x] T034 [P] Run existing reservation and rating tests in `QC Spot.Tests/Pages/IndexReservationTests.cs` and `QC Spot.Tests/Pages/IndexRatingTests.cs` to confirm unchanged behavior.
- [x] T035 [P] Run team-filter and JSON-feed tests in `QC Spot.Tests/Pages/IndexAvailabilityTests.cs` and `QC Spot.Tests/Integration/OpenSpotsFeedTests.cs` to confirm parameterless projections remain unchanged.
- [x] T036 [P] Run schedule, weather, and responsive page tests in `QC Spot.Tests/Integration/` to confirm unrelated page behavior and accessibility remain unchanged.
- [x] T042 [P] Add README acceptance tests in `QC Spot.Tests/Pages/IndexListingGeocodingAcceptanceTests.cs` for README Requirement 104.0 example 5.1 ("412 Elm St, Cincinnati, OH 45220", 2 spaces, $30, Bengals game → saved with geocoder coordinates and shown under the host's listings) and example 5.2 ("123 Nowhere Rd" no match → "We couldn't find that address", nothing saved), using a fake `IAddressGeocoder` (SC-003).
- [x] T043 [P] Add legacy-compatibility tests in `QC Spot.Tests/Services/SqlQcSpotStoreTests.cs` and `QC Spot.Tests/Services/InMemoryQcSpotStoreTests.cs` confirming a listing with null `Latitude`, `Longitude`, and `MatchedAddress` still loads, appears on the home page and open-spots feed, and can be reserved; and that existing listing validation messages are unchanged.
- [x] T044 [US1] Add a success-message test in `QC Spot.Tests/Pages/IndexListingTests.cs` asserting `TempData["Success"]` after `OnPostListAsync` includes the matched address (FR-013).
- [x] T037 Run the complete `QC Spot.Tests/QC Spot.Tests.csproj` suite and resolve failures without weakening existing assertions or changing out-of-scope behavior.

## Phase 7: Polish and Cross-Cutting Validation

- [x] T038 Run `dotnet ef migrations list` and `dotnet build "QC Spot.slnx"`; verify the additive migration and Azure SQL model compile without warnings caused by this feature.
- [x] T039 Run every scenario in `specs/005-address-geocoding/quickstart.md`, including valid, no-match, outside-area, unavailable-service, privacy, and regression flows.
- [x] T040 Review implementation and tests against `specs/005-address-geocoding/spec.md`, `specs/005-address-geocoding/plan.md`, `.specify/memory/constitution.md`, and `specs/005-address-geocoding/contracts/census-geocoder.md`; record any intentionally deferred risks in the review.
- [x] T041 Run `dotnet test "QC Spot.slnx"` and confirm all tests pass on .NET 10 before reporting completion.

## Phase 8: Convergence

- [ ] T045 [CONVERGENCE] Align the typed geocode result contract with the approved plan by representing the out-of-area outcome explicitly (or by documenting and testing an equivalent typed policy result) so Found, NotFound, OutsideArea, and Unavailable remain distinguishable at the service boundary.
- [ ] T046 [CONVERGENCE] Pass the Razor request cancellation token (`HttpContext.RequestAborted`) from `IndexModel.OnPostListAsync` into `IAddressGeocoder.GeocodeAsync` and add a test proving caller cancellation propagates without being misclassified as a timeout.
- [ ] T047 [CONVERGENCE] Remove exception objects or other address-bearing data from Census geocoder failure logs, especially `HttpRequestException` logging, and add a regression test that captures exception messages containing request data and verifies no homeowner address, matched address, or request URL is emitted.
- [ ] T048 [CONVERGENCE] Add EF-backed geocoded-listing round-trip coverage verifying `MatchedAddress`, `Latitude`, `Longitude`, and calculated `WalkingDistance` persist and reload through `SqlQcSpotStore`.
- [ ] T049 [CONVERGENCE] Complete legacy compatibility integration coverage for both stores by verifying null-location listings remain visible through home/open-spots projections and remain reservable, while preserving existing validation behavior.
- [ ] T050 [CONVERGENCE] Add Census HTTP contract assertions for the configured base URL, URL-encoded address, `benchmark=Public_AR_Current`, `format=json`, and first-match parsing without logging request details.
