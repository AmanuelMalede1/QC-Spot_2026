# Data Model: Filter Parking Spots by Team

## Existing entities used

### `Team`

- **Location**: `QC Spot/Models/HomeGame.cs`
- **Values**: `Bengals`, `Reds`, `FcCincinnati`
- **Display rule**: `FcCincinnati` is presented as `FC Cincinnati`; the other values use their enum names.
- **No change**: No new enum member or persisted team record is introduced.

### `HomeGame`

- **Relationship**: A home game has one `Team` and an upcoming/completed state derived from its start time.
- **Filter rule**: A team-filtered listing must have a matching `HomeGame.Team` and the existing marketplace rule must consider that game upcoming.

### `ParkingSpotListing`

- **Relationship**: A listing references a home game by `HomeGameId` and is eligible only when open and associated with an upcoming game.
- **Filter rule**: Apply the optional team constraint to the referenced home game while retaining the existing open-listing predicate.

## Request state

### Home-page team filter

- **Representation**: Nullable `Team` property on `IndexModel`, bound from the GET query string.
- **Null meaning**: All teams / no team constraint.
- **Valid values**: The three existing `Team` enum values.
- **Invalid values**: Normalize to null and use the unfiltered result rather than returning an error page.
- **Persistence**: Query string only; no database, session, cookie, or browser-storage state.

## Ordering and transitions

- **Ordering**: Keep `WalkingDistance` ascending, then `HomeGameId` ascending, after applying open/upcoming/team predicates.
- **Selection transitions**: All teams → a team applies the corresponding constraint; a team → All teams removes it; reload restores the state from the URL.
- **Empty state**: A filtered result with zero projections renders the team-specific friendly message; the existing all-team empty message remains unchanged.
