# Implementation Plan: Sort Parking Spots by Price

**Branch**: `Sort-Spots-by-Price-maledeat` | **Date**: 2026-11-06 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/002-sort-spots-by-price/spec.md`

## Summary

Add fan-controlled ordering for available parking spots on the Razor Pages home page. The marketplace service will own the sorting rules through a `SpotSortOrder` enum with `Distance`, `PriceLowToHigh`, and `PriceHighToLow` values mapped from `distance`, `price-asc`, and `price-desc` query values. The existing parameterless `GetOpenSpotProjections()` method will remain unchanged so `/open-spots.json` and `OpenSpots.cshtml.cs` retain closest-first behavior.

The page model will normalize the query value and pass the enum to a new marketplace overload. The home page will use an accessible GET form with a labeled select and Apply button, without JavaScript, and reservation forms will carry the selected sort in a hidden field. Tests will be written before implementation and will cover service ordering, page handlers, reservation state, and feed regression behavior. Markup and accessibility will be verified manually rather than through a new web-testing dependency or `ResponsivePageTests.cs`.

## Technical Context

**Language/Version**: C# on .NET 10

**Primary Dependencies**: ASP.NET Core Razor Pages, built-in model binding and validation, MSTest; no new dependencies

**Storage**: Existing process-scoped in-memory store; no new persistence

**Testing**: MSTest project in `QC Spot.Tests`; service unit tests, Razor Page handler tests, and JSON feed regression/integration tests

**Target Platform**: ASP.NET Core Razor Pages running locally in Visual Studio 2026 and in the existing deployment environment

**Project Type**: Server-rendered Razor Pages web application

**Performance Goals**: Sorting must remain bounded by the current in-memory open-spot collection and avoid additional data-store round trips; the existing page and feed response goals remain unchanged.

**Constraints**: Keep the parameterless `GetOpenSpotProjections()` and `/open-spots.json` closest-first contract unchanged; use `SpotSortOrder`; accept only the documented query values; normalize missing or unknown values to `Distance`; use price, walking distance, game start time, and listing ID as the deterministic ordering keys; require no JavaScript for applying a sort.

**Scale/Scope**: Initial small in-memory marketplace with one Razor Pages application, one home-page sort control, and no team-filtering or feed-sorting scope.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle | Status | Reason |
|---|---|---|
| I. Code Quality | PASS | Sorting is placed in the marketplace service with an explicit enum and overload; the page model is limited to query normalization and orchestration. |
| II. Test-First Delivery | PASS | Tests are planned and will be added before implementation for service ordering, page behavior, reservation sort retention, and invalid/default values. |
| III. Integration and Regression Coverage | PASS | Tests cover the page-to-service boundary and verify that the existing JSON feed remains closest-first through the unchanged parameterless method. |
| IV. Consistent User Experience | PASS | The existing Razor Page and Bootstrap patterns are reused; the select is labeled, the Apply button works without JavaScript, keyboard navigation does not submit prematurely, and the selected sort is retained through reservation posts. |
| V. Performance by Design | PASS | This is not performance-sensitive: sorting is an in-memory O(n log n) operation over already-loaded open spots, performs no extra store reads, and the expected small n does not justify separate measurement infrastructure. |

## Project Structure

### Documentation (this feature)

```text
specs/002-sort-spots-by-price/
├── spec.md       # Approved feature specification
├── plan.md       # This implementation plan
├── research.md   # Phase 0 decisions
├── data-model.md # Sort contract and ordering data
└── quickstart.md # Build, test, and manual validation steps
```

No `contracts/` directory is required because the existing `/open-spots.json` contract is explicitly unchanged and does not accept a sort option.

### Source Code (repository root)

```text
QC Spot/
├── Services/
│   ├── IQcSpotMarketplace.cs     # Add the sorted projection overload
│   ├── QcSpotMarketplace.cs      # Own SpotSortOrder sorting rules
│   └── SpotSortOrder.cs          # Add Distance, PriceLowToHigh, PriceHighToLow
└── Pages/
	├── Index.cshtml.cs           # Normalize query value and pass enum to service
	└── Index.cshtml              # GET select, Apply button, reservation hidden sort

QC Spot.Tests/
├── Services/
│   └── QcSpotMarketplaceSortingTests.cs # Service ordering and feed-preservation tests
├── Pages/
│   ├── IndexAvailabilityTests.cs        # Query normalization and ordering behavior
│   └── IndexReservationTests.cs         # Selected sort retention after reservation
└── Integration/
	└── OpenSpotsFeedTests.cs            # Existing closest-first feed regression coverage
```

**Structure Decision**: Extend the existing single .NET 10 Razor Pages application and MSTest project. Keep sorting in `QcSpotMarketplace`, preserve the parameterless projection API for the feed, and keep page-specific input handling in `IndexModel` and `Index.cshtml`.

## Known Risks

- On the current master branch, `IndexModel` properties `Listing`, `Reservation`, and `Rating` are not marked with `[BindProperty]`, so form posts do not bind those inputs.
- Once those properties are bound, each POST handler currently validates all three input models, so the empty rating form can block listing submissions.
- This pre-existing defect must be fixed in `QC Spot/Pages/Index.cshtml.cs` for FR-016 reservation sort retention and the existing listing/reservation browser flows to work.
- The defect remediation must add `[BindProperty]` to all three properties and make each POST handler validate only its own input keys; it is included in the US2 task sequence before the hidden reservation sort field task.

## Complexity Tracking

No constitution violations are expected; no complexity exception is required.

| Violation | Why Needed | Simpler Alternative Rejected Because |
|---|---|---|
| None | N/A | The existing service, page, and test project provide the required boundaries without adding a dependency, persistence layer, or new application project. |
