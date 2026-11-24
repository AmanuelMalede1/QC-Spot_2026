# Data Model: Cancel Parking Reservation

## Reservation

The existing reservation record continues to identify one fan's booking and its listing.

| Field | Existing / planned | Meaning and constraints |
|---|---|---|
| `Id` | Existing | Unique confirmation ID supplied to identify the reservation |
| `ListingId` | Existing | ID of the parking listing whose capacity the reservation occupies |
| `Email` | Existing | Trimmed email supplied at booking; must match case-insensitively on cancellation |
| `FanName` | Existing | Fan-provided booking name; not used as the cancellation ownership credential |
| `LicensePlate` | Existing | Booking detail; not needed to cancel |
| `PriceAtConfirmation` | Existing | Price snapshot; unchanged by cancellation |
| `CreatedAt` | Existing | Reservation creation time; unchanged by cancellation |
| `RatingSubmitted` | Existing | Existing rating state; cancellation does not otherwise change rating behavior |
| `IsCanceled` | Planned | Defaults to `false`; becomes `true` once after a successful cancellation |

### Reservation lifecycle

```text
Active -- successful owner cancellation before game start --> Canceled
Active -- unknown ID / wrong email / game started ---------> Active (no change)
Canceled -- repeat cancellation ---------------------------> Canceled (no change)
```

A canceled reservation is retained rather than deleted, so retries can be rejected without restoring capacity again.

## ParkingSpotListing

No new field is required.

| Field | Meaning and constraints |
|---|---|
| `TotalSpaces` | Existing total capacity |
| `ReservedSpaces` | Existing count of active reserved spaces; decrement by one on the first successful cancellation only |
| `AvailableSpaces` | Existing derived value `max(0, TotalSpaces - ReservedSpaces)` |
| `IsOpen` | Existing derived indicator; becomes true when restored capacity is positive |

Each current reservation consumes one space, so a valid cancellation restores exactly one space to its listing.

## HomeGame

The existing `Start` timestamp determines cancellation eligibility. Cancellation is accepted only when the associated game starts in the future; at or after start, it is rejected without changing reservation or listing state.

## Relationships and invariants

- Each reservation references one parking listing.
- The listing references the home game that controls its cancellation cutoff.
- A cancellation requires an active reservation, matching confirmation ID and booking email, and a game that has not started.
- Reservation state transition and listing capacity decrement occur atomically under the in-memory store's existing synchronization lock.
- Open spots and the JSON feed continue to derive from listing availability; no feed schema change is needed.
