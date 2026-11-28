# Data Model: Neighborhood Insights

## NeighborhoodInsightSnapshot

Represents one normalized row from the latest successful Metro Biz Advisor snapshot.

| Field | Type | Required | Rules |
|---|---|---:|---|
| `Id` | `int` | yes | Provider record identifier; retained for traceability within the normalized snapshot. |
| `Neighborhood` | `string` | yes | Trimmed display name; non-empty; deduplication key is case-insensitive trimmed text. |
| `BusinessType` | `string` | yes | Trimmed non-empty provider value. |
| `ReportedCrimes` | `int` | yes | Must parse as an integer. |
| `BuildingPermits` | `int` | yes | Must parse as an integer. |
| `SafetyScore` | `decimal` | yes | Inclusive range 0–100; page formats to one decimal place. |
| `GrowthScore` | `decimal` | yes | Inclusive range 0–100. |
| `OverallScore` | `decimal` | yes | Inclusive range 0–100; drives descending display order. |
| `SavedAtUtc` | `DateTimeOffset` | yes | Source timestamp interpreted as UTC when no offset/Z is supplied. |
| `SnapshotUpdatedAtUtc` | `DateTimeOffset` | yes | Timestamp of the successful refresh that published this row. |

### Normalization rules

1. Parse the top-level response as an array.
2. Skip items missing required fields, with invalid numeric/timestamp values, or with scores outside 0–100.
3. Trim `Neighborhood` and `BusinessType`.
4. Group by trimmed neighborhood using case-insensitive comparison.
5. Keep the latest `SavedAtUtc`; on equal timestamps keep the highest `OverallScore`.
6. Sort by `OverallScore` descending, then `Neighborhood` ascending using ordinal case-insensitive comparison.
7. Retain at most the first 10 rows for page/API display and persistence.

## NeighborhoodInsightRefreshState

Provider-level state, keyed by a constant provider name such as `MetroBizAdvisor`.

| Field | Type | Required | Rules |
|---|---|---:|---|
| `Provider` | `string` | yes | Primary key; fixed provider identifier. |
| `LastAttemptedUtc` | `DateTimeOffset?` | no | Updated for each attempted refresh. |
| `LastSuccessfulUtc` | `DateTimeOffset?` | no | Updated only after a valid snapshot is published. |
| `LastErrorCategory` | `string?` | no | Safe category such as timeout, http-status, invalid-json, schema, or database. No URL/body/exception text. |
| `SnapshotUpdatedAtUtc` | `DateTimeOffset?` | no | Timestamp represented by the currently persisted snapshot. |

## In-memory snapshot state

`NeighborhoodInsightsCatalog` exposes a read-only projection containing:

- `IReadOnlyList<NeighborhoodInsightSnapshot>` limited to the displayed rows.
- `UpdatedAtUtc`, nullable when no successful snapshot exists.
- `IsStale`, true when the current rows are retained after a failed refresh.
- `HasSnapshot`, distinguishing an empty successful snapshot from no available snapshot.

Reads use an immutable/reference-swapped snapshot under synchronization. Page and JSON endpoint reads never call the database or provider.

## Persistence lifecycle

- Startup/background worker calls `LoadAsync` once and loads the latest rows and provider state from EF Core.
- A successful provider refresh normalizes and publishes the new in-memory snapshot, then replaces the persisted row set and updates refresh state.
- A failed refresh leaves the previous rows unchanged, marks the in-memory state stale when a previous snapshot exists, and records only safe refresh metadata.
- Existing tables and entities are untouched. The migration is additive and introduces the snapshot and refresh-state tables.
