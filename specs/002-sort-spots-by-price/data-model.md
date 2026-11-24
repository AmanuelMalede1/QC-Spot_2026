# Data Model: Sort Parking Spots by Price

## SpotSortOrder

Represents the normalized ordering selected for the home page.

| Value | Query value | Meaning |
|---|---|---|
| `Distance` | `distance` | Closest first; ascending walking distance. This is the default and fallback. |
| `PriceLowToHigh` | `price-asc` | Lowest price first. |
| `PriceHighToLow` | `price-desc` | Highest price first. |

Unknown or missing query values normalize to `Distance` at the page-model boundary.

## Available Spot Projection

The existing public spot projection supplies the values needed for ordering:

| Field | Sorting role |
|---|---|
| `PricePerSpot` | Primary key for `PriceLowToHigh` and `PriceHighToLow`. |
| `WalkingDistance` | Secondary key for both price orders; ascending, so closer spots win ties. |
| `Game.Start` | Tertiary key when price and walking distance are equal; ascending. |
| `Id` | Final deterministic key when all preceding values are equal; ascending listing ID. |

The projection remains privacy-safe and contains no homeowner name, email address, or license plate.

## Marketplace Projection Operations

- `GetOpenSpotProjections()` remains the existing parameterless operation used by `/open-spots.json` and returns the established closest-first order.
- `GetOpenSpotProjections(SpotSortOrder sortOrder)` is the new home-page operation.
- The overload does not change availability filtering, projection contents, reservation state, weather behavior, or the feed operation.

## Request State

- The home page receives an optional `Sort` query value.
- The page model normalizes it to `SpotSortOrder` and retains the canonical query value for rendering.
- Reservation forms carry the current sort query value in a hidden field so the subsequent page response preserves the selected order.
- Sort state is not persisted in the in-memory store, session, or cookies.
