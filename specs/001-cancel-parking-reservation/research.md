# Research: Cancel Parking Reservation

## Decisions

### Reservation identification and ownership

- **Decision**: The cancellation form submits the existing reservation confirmation ID and the email used at booking. The operation must require both to match before changing state.
- **Rationale**: `Reservation` already has a unique `Guid Id` and an `Email`; the current application has no fan account/sign-in flow. The existing rating flow asks the fan for the reservation confirmation ID, establishing the identifier terminology and format.
- **Alternatives considered**: Adding user accounts would expand scope and require new identity/persistence work. Searching by email alone would make it harder to target one reservation and would expose more reservation data.

### Atomic cancellation and capacity restoration

- **Decision**: Add cancellation in the existing store under its `_sync` lock. In the same critical section, validate the reservation, email, listing/game, active state, and game start time; mark the reservation canceled and decrement the listing's reserved-space count exactly once.
- **Rationale**: `TryReserve` already updates listing capacity and adds its reservation under this lock. Mirroring this pattern prevents repeat submissions or concurrent requests from restoring capacity more than once.
- **Alternatives considered**: Updating the reservation and listing separately outside the lock could produce double restoration or inconsistent availability. Deleting the reservation would lose the lifecycle state needed to reject repeat cancellation and preserve history.

### Cancellation cutoff and email comparison

- **Decision**: Reject cancellation when the associated game's `Start` is less than or equal to the current time, matching the existing `HomeGame.IsCompleted` boundary. Trim supplied email and compare without case sensitivity.
- **Rationale**: The clarification sets the cutoff at game start. Reservation creation trims email and validates addresses case-insensitively; case-insensitive comparison makes cancellation consistent with that behavior.
- **Alternatives considered**: Allowing cancellation until game completion would contradict the clarification. Case-sensitive matching would reject equivalent email casing.

### Form binding on the shared home page

- **Decision**: Make the reservation and cancellation handlers asynchronous and explicitly bind only their own prefixed input models with `TryUpdateModelAsync`. Follow PR #6's `ClearOtherFormState(activePrefix)` pattern only as needed to prevent unrelated page form state from invalidating the active submission.
- **Rationale**: The forms coexist on `Index.cshtml`; ordinary page-handler model binding can validate unrelated form properties and the current base handlers do not explicitly bind input. Prefix-scoped update ensures each handler reads only its own form.
- **Alternatives considered**: Binding the entire page model or adding binding behavior to unrelated listing/rating handlers would increase risk and touch shared code beyond this feature. PR #6 changes shared files for team filtering and other handlers; incorporate only the minimal relevant pattern rather than transplanting its full diff.

### Existing open-spots feed

- **Decision**: Keep the JSON feed schema and endpoint unchanged. Derive restored availability through the existing `AvailableSpaces` projection after reserved spaces are decremented.
- **Rationale**: The feed already serializes open spot projections and does not need a cancellation-specific representation.
- **Alternatives considered**: Adding cancellation fields or a new endpoint duplicates state and is not required by the spec.

## Repository Findings

- `Reservation` currently stores an `Id`, `ListingId`, booking `Email`, and rating state; it has no cancellation marker.
- `IndexModel` already sets `ConfirmedReservation` after a successful reservation, but `Index.cshtml` does not currently render its confirmation ID. The cancellation flow must show the ID after booking so the fan can use the selected confirmation-ID/email lookup.
- `InMemoryQcSpotStore.TryReserve` increments `ParkingSpotListing.ReservedSpaces` and adds the reservation under one lock. Each reservation occupies one space.
- `ParkingSpotListing.AvailableSpaces` is `TotalSpaces - ReservedSpaces`; `IsOpen` follows the derived availability.
- `HomeGame.IsCompleted` is true when the game start is at or before the current time.
- `QcSpotMarketplace.GetOpenSpotProjections` uses the listing availability projection. `OpenSpotsModel` returns those projections as the existing JSON feed.
- PR #6's relevant binding pattern is to clear unrelated model state, then call `TryUpdateModelAsync` with an explicit input prefix. Its broader changes to listing/rating handlers and filtering are outside this feature's scope.

## Privacy and Error Handling

- Do not write booking email, confirmation ID, or license plate to logs.
- Return friendly validation feedback through the existing page model error/status patterns. A wrong email must never cause a state or capacity change.
- A missing or already-canceled reservation must not throw or change availability.
