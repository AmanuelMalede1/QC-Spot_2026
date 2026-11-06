# Implementation Plan: Filter Parking Spots by Team

**Branch**: `Filter-spots-by-team-bampohka` | **Date**: 2026-11-04 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from [spec.md](spec.md)

## Summary

Add an optional team filter to the in-memory marketplace’s open-listing query and expose it on the Razor Pages home page. The home page will bind a nullable `Team` from the GET query string with `[BindProperty(SupportsGet = true)]`, render a native labeled selector from the existing `Team` enum, and pass the selection through the existing projection path. A null selection preserves All teams behavior, while a valid team limits results to open listings for upcoming home games for that team and retains closest-first ordering. The JSON feed continues its existing parameterless call, and reservation, listing, rating, and upcoming-game behavior remain unchanged.

## Technical Context

**Language/Version**: C# on .NET 10 with ASP.NET Core Razor Pages

**Primary Dependencies**: Existing `QC_Spot.Models`, `IQcSpotMarketplace`/`QcSpotMarketplace`, Razor Pages model binding, and Bootstrap classes already used by the page; no new dependencies

**Storage**: Existing singleton `InMemoryQcSpotStore`; no schema, persistence, or migration changes

**Testing**: Existing MSTest project with unit/page tests and integration-style `IndexModel` tests that seed the catalog, in-memory store, and marketplace; use `dotnet test` and `dotnet build` with no new packages

**Target Platform**: .NET 10 Razor Pages application running locally in Visual Studio Community 2026 and deployed to Azure; responsive Android and iOS phone browsers

**Project Type**: Server-rendered Razor Pages web application

**Performance Goals**: Preserve the existing single in-memory listing traversal and ordering; filtered home-page results should render within the specification target of 3 seconds under the current supported data volume

**Constraints**: No new storage or dependencies; use the existing `Team` enum; keep the filter in the home-page available-list path; preserve the JSON feed, reservation, listing, rating, and upcoming-game behavior; use a visible labeled, touch-operable native select; safely treat absent or invalid selections as All teams

**Scale/Scope**: One home-page query/filter, one marketplace service contract, one implementation, and focused regression tests in the existing QC Spot solution

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **Code Quality**: PASS — filtering remains in the marketplace service, the page only binds and passes the selection, and the existing enum/domain vocabulary is reused.
- **Test-First Delivery**: PASS — the implementation plan includes marketplace, page-handler/model-binding, markup/accessibility, and regression tests before completion.
- **Integration and Regression Coverage**: PASS — the plan preserves and verifies the JSON feed plus reservation, listing, rating, and upcoming-game paths.
- **Consistent User Experience**: PASS — the plan uses the existing page styling, a visible label, native select semantics, mobile-responsive layout, and a friendly no-match message.
- **Performance by Design**: PASS — the optional predicate is applied during the existing in-memory listing query, with no additional round trips or unbounded work.
- **.NET 10/Razor Pages constraint**: PASS — all changes stay within the existing .NET 10 Razor Pages application.

## Project Structure

### Documentation (this feature)

```text
.specify/features/team-filter/
├── plan.md              # This file (/speckit-plan command output)
├── research.md          # Phase 0 output (/speckit-plan command)
├── data-model.md        # Phase 1 output (/speckit-plan command)
├── quickstart.md        # Phase 1 output (/speckit-plan command)
├── contracts/           # Phase 1 output (/speckit-plan command)
└── tasks.md             # Phase 2 output (/speckit-tasks command - NOT created by /speckit-plan)
```

### Source Code (repository root)

```text
QC Spot/
├── Models/HomeGame.cs                 # Existing Team enum and display naming
├── Services/IQcSpotMarketplace.cs     # Optional Team? query contract
├── Services/QcSpotMarketplace.cs      # Team predicate plus existing ordering
└── Pages/
    ├── Index.cshtml.cs                 # GET-bound Team? and filtered page load
    └── Index.cshtml                    # Labeled native selector and empty state

QC Spot.Tests/
├── Pages/IndexAvailabilityTests.cs     # Team filtering and page behavior
├── Integration/ResponsivePageTests.cs  # Labeled/mobile-friendly markup regression
├── Integration/OpenSpotsFeedTests.cs   # Parameterless JSON-feed regression
└── Integration/TeamFilterPageTests.cs # Seeded IndexModel filter/reload/invalid-input checks
```

**Structure Decision**: Use the existing single Razor Pages project and its MSTest project. No new project, data store, API endpoint, migration, or client-side package is needed. The service contract and implementation own filtering; the home page owns query binding and presentation.

## Implementation Design

1. **Marketplace contract and filtering**
   - Change `IQcSpotMarketplace.GetOpenListings` to accept `Team? team = null`.
   - Change the projection path used by the home page to accept the same optional value while retaining a parameterless call for existing consumers.
   - In `QcSpotMarketplace`, retain the current `IsOpen` and upcoming-game predicate, add the team predicate only when `team.HasValue`, then keep `WalkingDistance` and `HomeGameId` ordering unchanged.
   - Keep `/OpenSpots` calling the projection method with no argument so its JSON shape and unfiltered semantics do not change.

2. **Home-page state and loading**
   - Add `[BindProperty(SupportsGet = true)] public Team? Team { get; set; }` to `IndexModel`.
    - Normalize unsupported query input to the All teams/null state without displaying a model-binding error to the fan; valid query values are exactly `Bengals`, `Reds`, and `FcCincinnati`, matched case-insensitively.
   - Pass the normalized selection to `GetOpenSpotProjections` in `LoadPage`; continue loading `UpcomingGames` through the existing unfiltered method.
    - Keep reservation, listing, and rating forms and handlers unchanged; the selected team persists only through the GET URL.

3. **Razor markup and responsive behavior**
   - Place a labeled `select` above the available-parking list, using `Model.Team` and the existing enum values.
   - Render `All teams` as the empty/null option and display `FC Cincinnati` for `Team.FcCincinnati`.
   - Submit selection through a GET request so the chosen team is present in the URL and reloadable.
   - Retain the current spot cards and reservation forms. Use the existing responsive Bootstrap classes and show the team-specific friendly no-match message only for a valid non-null filter with zero results.

4. **Automated verification**
    - Extend focused marketplace/page tests to cover all-team default, each supported team, upcoming-game exclusion, no-match results, closest-first ordering, URL-bound selection, and invalid-selection fallback. Integration-style checks must seed the catalog, in-memory store, and marketplace, set `IndexModel.Team` as query binding would, call `OnGet`, and assert results; no new packages are permitted.
    - Extend markup checks for the visible label, native select options, location above the parking list, and responsive/accessibility semantics, including Chrome DevTools device-mode checks for Pixel 7 and iPhone 14 layouts.
    - Measure a seeded filtered `OnGet` with `System.Diagnostics.Stopwatch` and verify it completes within 3 seconds.
   - Keep and run existing feed, reservation, listing, rating, and upcoming-game tests to prove unchanged behavior.
