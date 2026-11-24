# Home Page Team Filter Contract

## Route/query contract

- **Page**: `/`
- **Parameter**: `team`
- **All teams**: Parameter absent or empty.
- **Supported values**: Enum-compatible values for `Bengals`, `Reds`, and `FcCincinnati`.
- **Invalid values**: Treated as All teams; the page remains usable and does not expose a binding error to the fan.
- **Reload behavior**: A URL containing a valid `team` value reproduces the selected option and its filtered open-spot list.

## UI contract

- A visible label identifies the selector as the parking team filter.
- The selector appears above the “Available parking, closest first” heading/list.
- Options are All teams, Bengals, Reds, and FC Cincinnati.
- The control is a native touch-operable select and uses the existing responsive form styling.
- Matching spots retain their existing cards, reservation controls, and closest-first ordering.
- A valid team with no matching open spots displays “No open spots for this team yet.” or equivalent friendly wording.

## Unchanged contracts

- `/OpenSpots` continues calling the marketplace projection query without a team and returns the same JSON shape and unfiltered semantics.
- Reservation, listing, and rating handlers retain their existing validation and marketplace operations.
- The upcoming games section remains unfiltered and uses the existing upcoming-game query.
