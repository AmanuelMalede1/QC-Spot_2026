# Quickstart: Team Filter Validation

## Prerequisites

- .NET 10 SDK compatible with the repository.
- Visual Studio Community 2026 or the repository’s PowerShell environment.
- Repository checked out on the existing `Filter-spots-by-team-bampohka` branch.

## Automated validation

From the repository root:

```powershell
dotnet test
 dotnet build
```

Expected results:

- Marketplace tests verify All teams, each supported team, upcoming-game exclusion, open-listing filtering, and closest-first ordering.
- Razor Page tests verify GET binding, invalid/absent fallback, selected-option rendering, no-match messaging, and unchanged upcoming-game counts.
- Responsive markup tests verify a visible label and native select near the available-parking section.
- Existing JSON feed, reservation, listing, and rating tests remain green.

## Manual home-page checks

1. Run the Razor Pages application from Visual Studio 2026 or with the project’s normal local launch profile.
2. Open `/` and confirm All teams is selected and all open spots appear closest first.
3. Select Bengals, Reds, and FC Cincinnati in turn; confirm the URL contains the selection and only matching upcoming-game spots appear.
4. Reload a filtered URL; confirm the selection and results persist.
5. Use a valid team with no open spots; confirm the friendly no-match message.
6. Open the selector on representative Android and iOS phone browsers; confirm the visible label, native touch selection, and responsive layout.
7. Verify the upcoming games section, reservation flow, listing flow, rating flow, and `/OpenSpots` JSON feed still behave as before.

## Scope guard

No migrations, new storage, new dependencies, JSON-feed filter, or changes to reservation/listing/rating business rules are expected.
