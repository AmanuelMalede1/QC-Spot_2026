# Data Model: Real Cincinnati Home Game Schedules

## HomeGame

The existing domain model remains the page and marketplace projection used by parking listings.

| Field | Type | Rules |
|---|---|---|
| `Id` | `Guid` | Deterministically derived from `Source` and `SourceGameId`; never generated per refresh. Existing parking listings continue to reference this value. |
| `Team` | `Team` | One of `Bengals`, `Reds`, or `FcCincinnati`. |
| `Opponent` | `string` | Required normalized opponent display name; must not be the Cincinnati team. |
| `Start` | `DateTimeOffset` | UTC-normalized event start instant exposed through the existing model. |
| `Stadium` | `string` | Required venue display name. |
| `IsCompleted` | computed | True when `Start` is at or before the current instant. |
| `Source` | `string` | Canonical provider key: `mlb-reds`, `espn-bengals`, or `espn-fc-cincinnati`. |
| `SourceGameId` | `string` | Provider's `gamePk` or ESPN `id`; required and unique within `Source`. |

`Opponent` and provider identity are additions to the normalized game data needed by the home page and stable identity rules. The existing `IHomeGameCatalog` method signatures remain unchanged.

## Persisted HomeGameSnapshot

A SQL row represents the latest successfully normalized snapshot for one provider event.

| Field | Type | Rules |
|---|---|---|
| `Id` | `Guid` | Primary key and stable application game ID. |
| `Source` | `string` | Required, indexed. |
| `SourceGameId` | `string` | Required, indexed with `Source` as a unique pair. |
| `Team` | `int` | Required enum value. |
| `Opponent` | `string` | Required. |
| `StartUtc` | `DateTimeOffset` or UTC-compatible SQL type | Required. |
| `Stadium` | `string` | Required. |
| `LastSuccessfulRefreshUtc` | `DateTimeOffset` | Indicates when this provider event was last accepted. |
| `IsActive` | `bool` | Current provider snapshot membership; successful refreshes deactivate missing records for that provider without deleting records referenced by listings. |

The table must have a unique index on `(Source, SourceGameId)` and an index supporting upcoming-game reads by `StartUtc` and `IsActive`. Historical/inactive rows remain available for saved listing resolution and ratings, but only active upcoming rows are shown on the home page.

## Refresh state

Provider-level refresh state is persisted or represented alongside the snapshot so the worker can distinguish a failed attempt from a successful empty schedule. At minimum it records:

- provider key;
- last attempted refresh time;
- last successful refresh time;
- failure status for diagnostics, without exposing details to visitors.

A failed attempt MUST NOT deactivate the provider's last successful records. A successful empty response MUST replace that provider's active snapshot with no active games.

## Relationships and compatibility

- `ParkingSpotListing.HomeGameId` continues to reference `HomeGameSnapshot.Id` by application lookup, preserving the existing model contract.
- Existing seeded IDs must be handled during migration/compatibility work so existing listings do not fail lookup merely because the seeded catalog implementation is replaced.
- No database foreign key is required for `HomeGameId` if that matches the current store design; lookup behavior and migration tests must protect the reference contract.
