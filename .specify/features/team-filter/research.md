# Research: Filter Parking Spots by Team

## Decision: Use the existing `Team` enum and nullable selection

- **Decision**: Represent a home-page filter as `Team?`, where `null` means All teams; render the supported enum values using their existing display names, including `FcCincinnati` as `FC Cincinnati`.
- **Rationale**: The repository already owns the supported team vocabulary in `QC Spot/Models/HomeGame.cs`. A nullable value avoids adding an `AllTeams` domain enum member and keeps the existing game/listing model unchanged.
- **Alternatives considered**: A new string-based team catalog was rejected because it duplicates the existing domain values and increases parsing risk. Adding `AllTeams` to `Team` was rejected because All teams is a filter state, not a real team.

## Decision: Preserve existing marketplace callers with an optional parameter

- **Decision**: Add `Team? team = null` to the open-listings query and the projection path that consumes it. A null value retains the current unfiltered behavior; the JSON feed continues calling the projection method without a team.
- **Rationale**: Existing callers remain source-compatible, and filtering occurs before the existing distance and home-game ordering is materialized.
- **Alternatives considered**: Filtering in the Razor Page was rejected because it duplicates marketplace rules and could diverge from the JSON/open-listing behavior. A separate team-specific method was rejected because it expands the interface without needing a new operation.

## Decision: Bind the filter through the home-page query string

- **Decision**: Add a nullable `Team` property to `IndexModel` with `[BindProperty(SupportsGet = true)]`; load home-page projections using that value. The dropdown submits a GET request so the selection is represented in the URL.
- **Rationale**: Query-string state is reloadable and shareable, matches the requested behavior, and does not add persistence or storage.
- **Alternatives considered**: Session, cookies, or browser storage were rejected because they add state outside the requested URL and conflict with the in-memory-only scope.

## Decision: Treat invalid or absent selections as All teams

- **Decision**: Keep the valid domain selection nullable and normalize invalid query input to null without exposing a validation error in the normal home-page view.
- **Rationale**: The specification requires unsupported selections to fall back safely to All teams. The normal enum model binding path can report a conversion error, so the page model must ensure that invalid filter input does not block or alter the existing page experience.
- **Alternatives considered**: Returning a client error was rejected because an invalid filter should not make the marketplace unavailable. Introducing a custom model binder was rejected as disproportionate for four fixed options.

## Decision: Use existing responsive form controls and test seams

- **Decision**: Add a labeled native `<select>` with the existing Bootstrap form classes above the parking list, and extend focused MSTest coverage for marketplace filtering, page binding, URL/markup behavior, and regressions.
- **Rationale**: Native select controls are touch-friendly on Android and iOS, reuse the page’s current responsive styles, and require no dependency or client-side state.
- **Alternatives considered**: A custom JavaScript dropdown was rejected because it adds complexity, accessibility risk, and no value over the native control.
