# Implementation Plan: Address Geocoding for Driveway Listings

**Branch**: `Address-Geocoding-bampohka` | **Date**: 2026-11-28 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/005-address-geocoding/spec.md`

## Summary

When a homeowner submits a driveway listing, look up the typed street address with the U.S. Census Geocoder one-line address service. Save the listing only when the first match has valid coordinates within 10 miles of Fountain Square; store the latitude, longitude, and standardized matched address alongside the original typed address, and set `WalkingDistance` from the Haversine distance to Fountain Square. No-match, outside-area, and unavailable results show the exact spec messages, keep the form values, and save nothing. The geocoder sits behind a replaceable `IAddressGeocoder` contract so tests never call the live service.

## Technical Context

**Language/Version**: C# with .NET 10 and nullable reference types

**Primary Dependencies**: ASP.NET Core Razor Pages, `HttpClientFactory`, `System.Text.Json`, Entity Framework Core 10 SQL Server, existing MSTest project

**Storage**: Azure SQL through the existing `QcSpotDbContext` (additive migration with nullable columns); existing in-memory store kept compatible; SQLite-backed isolated tests

**Testing**: MSTest unit tests (Haversine/service-area policy, response parsing, result mapping), HTTP contract tests with a stubbed handler, page-handler tests for each result state, persistence tests, and existing regression tests

**Target Platform**: Azure-hosted ASP.NET Core Razor Pages application, run locally in Visual Studio 2026

**Project Type**: Razor Pages web application

**Performance Goals**: One bounded geocoder request per listing submission; result or error shown within 5 seconds (SC-002); zero geocoder calls on page loads, browsing, reservations, or the open-spots feed

**Constraints**: Configurable base URL and timeout; first match is authoritative; coordinates must be finite and within valid ranges; never overwrite the typed address; never log the typed address, matched address, request URL, or raw response body; existing listings with null location fields stay readable; no new NuGet packages

**Scale/Scope**: One external endpoint, one request per listing POST, one fixed reference point, three new listing fields

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **Code quality**: PASS — HTTP client/parser, service-area policy, page workflow, and persistence have separate responsibilities behind `IAddressGeocoder`.
- **Test-first delivery**: PASS — parser, result mapping, distance policy, page-handler, and persistence tests are written before implementation (see tasks).
- **Integration/regression coverage**: PASS — stubbed HTTP contract tests, EF migration/persistence tests, and existing listing/reservation/feed regression tests are run.
- **Consistent UX**: PASS — errors use the existing Razor validation pattern with exact spec messages; successful listings show the matched address as confirmation.
- **Performance by design**: PASS — single bounded request only on listing POST; no page-time calls elsewhere.
- **Platform/dependency constraints**: PASS — existing .NET 10, Razor Pages, EF Core, Azure SQL, HttpClientFactory, and MSTest stack; no new dependency.

## Project Structure

### Documentation (this feature)

```text
specs/005-address-geocoding/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   └── census-geocoder.md
├── checklists/
│   └── requirements.md
└── tasks.md            # created by /speckit.tasks
```

### Source Code (repository root)

```text
QC Spot/
├── Data/
│   ├── Migrations/                    # new additive migration: Latitude, Longitude, MatchedAddress
│   └── QcSpotDbContext.cs             # map the new nullable columns
├── Models/
│   ├── ParkingSpotListing.cs          # add Latitude?, Longitude?, MatchedAddress?
│   └── GeocodeResult.cs               # new: Found / NotFound / OutsideArea / Unavailable
├── Pages/
│   ├── Index.cshtml                   # show matched address confirmation and geocode errors
│   ├── Index.cshtml.cs                # call geocoder in the listing POST before TryCreateListing
│   └── IndexListingInput.cs           # "Enter your street address" validation
├── Services/
│   ├── IAddressGeocoder.cs            # new contract
│   ├── CensusAddressGeocoder.cs       # new typed HttpClient adapter + parser
│   ├── CincinnatiServiceArea.cs       # new: Fountain Square constant, Haversine, 10-mile rule
│   ├── GeocoderOptions.cs             # new: BaseUrl, TimeoutSeconds
│   ├── QcSpotMarketplace.cs           # accept resolved location when creating a listing
│   ├── InMemoryQcSpotStore.cs         # carry new fields
│   └── SqlQcSpotStore.cs              # persist new fields
├── appsettings.json                   # Geocoder section
└── Program.cs                         # register options + AddHttpClient<IAddressGeocoder, CensusAddressGeocoder>

QC Spot.Tests/
├── Integration/
│   └── CensusGeocoderContractTests.cs
├── Pages/
│   └── IndexListingGeocodingTests.cs
└── Services/
    ├── CensusAddressGeocoderTests.cs
    ├── CincinnatiServiceAreaTests.cs
    └── GeocoderTestSupport.cs         # stub HttpMessageHandler + fake IAddressGeocoder
```

**Structure Decision**: Extend the existing single Razor Pages application and test project. Add the geocoder contract, Census adapter, service-area policy, and options under `Services/`; extend `ParkingSpotListing` and both stores; add one EF migration.

## Design Details

### Listing submission flow

1. `IndexListingInput` validation runs first; an empty or whitespace address returns "Enter your street address" and the geocoder is not called.
2. The listing POST handler calls `IAddressGeocoder.GeocodeAsync(address, cancellationToken)`.
3. `CensusAddressGeocoder` sends `GET {BaseUrl}/locations/onelineaddress?address={encoded}&benchmark=Public_AR_Current&format=json` with the configured timeout.
4. The parser reads only `result.addressMatches[0]`: `matchedAddress`, `coordinates.y` (latitude), `coordinates.x` (longitude), and validates them.
5. `CincinnatiServiceArea` computes the Haversine distance in miles to Fountain Square; more than 10 miles maps to `OutsideArea`.
6. On `Found`, the handler passes latitude, longitude, matched address, and distance to `QcSpotMarketplace.TryCreateListing`; the listing is saved, and the existing `TempData["Success"]` message shown after the redirect includes the matched address (FR-013).
7. On any other result, the handler adds the exact spec message to `ModelState`, returns the page with the submitted values, and does not call `TryCreateListing`.

### Result mapping

| Geocoder outcome | Result | Message | Saved |
|---|---|---|---|
| Valid first match within 10 miles | Found | Matched address confirmation | Yes |
| `addressMatches` empty | NotFound | We couldn't find that address | No |
| Valid match beyond 10 miles | OutsideArea | QC Spot only lists driveways in the Cincinnati area | No |
| Timeout, non-success status, malformed JSON, missing/invalid fields | Unavailable | We couldn't check your address right now. Please try again. | No |

### Persistence

`WalkingDistance` keeps its name for backward compatibility but now stores the straight-line Haversine distance in miles from Fountain Square, calculated by the app instead of typed by the host (FR-014).

Additive EF migration adds nullable `Latitude` (float), `Longitude` (float), and `MatchedAddress` (nvarchar) to `Listings`. Existing rows keep nulls and remain readable by reservations, ratings, team filter, schedules, weather, and the open-spots feed. `Address` is never modified by the geocoder. Applied by the existing `Database.Migrate()` at startup.

### Configuration

```json
"Geocoder": {
  "BaseUrl": "https://geocoding.geo.census.gov/geocoder",
  "TimeoutSeconds": 4
}
```

A 4-second request timeout keeps the full submission under the 5-second target. No API key is required.

### Error and logging policy

Log only the result state, HTTP status code when present, and exception type name. Never log the typed address, matched address, request URL, or response body. The page never shows an unhandled error when the geocoder fails (SC-004).

### Testing approach

- `CincinnatiServiceAreaTests`: Fountain Square is 0 miles; a downtown address is inside; a point just over 10 miles and a Dayton point are outside.
- `CensusAddressGeocoderTests`: parses the documented JSON; empty matches → NotFound; missing/NaN/out-of-range coordinates, non-200, timeout, and malformed JSON → Unavailable; URL-encodes the address; uses configured base URL.
- `IndexListingGeocodingTests`: README examples 5.1 and 5.2 with a fake geocoder; empty address skips the geocoder; Unavailable keeps form values; nothing is saved on failure.
- Persistence: new fields round-trip through `SqlQcSpotStore`; legacy rows with nulls still load.
- Regression: full existing MSTest suite passes.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| None | No constitution violations identified. | Existing project boundaries are sufficient. |
