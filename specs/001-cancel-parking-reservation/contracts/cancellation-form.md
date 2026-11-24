# Cancellation Form Contract

## User interaction

- The cancellation form is presented on the existing home page.
- After successful booking, the home page shows the reservation confirmation ID so the fan can retain and later enter it; the booking email remains the other required value.
- It submits a reservation confirmation ID and the booking email.
- Confirmation ID and email must both match an active reservation before cancellation is allowed; email matching ignores surrounding whitespace and case.
- Cancellation is available only before the associated game starts.
- Successful cancellation shows a confirmation. Unknown ID, wrong email, already-canceled reservation, or a started game produces friendly feedback without changing capacity.
- The reservation form and cancellation form submit independently. Each handler explicitly binds only its own named input prefix with `TryUpdateModelAsync`.

## Availability contract

- The successful cancellation restores one space to the associated listing exactly once.
- The restored spot appears in open spots when it has available capacity and its game is still upcoming.
- The existing open-spots JSON endpoint and response shape are unchanged; its spot projection reports the restored available-space value.
- Existing distance ordering and team filtering remain unchanged.

## Error and privacy behavior

- A rejected cancellation does not throw an unhandled exception or alter reservation/listing state.
- Error feedback must not expose sensitive implementation details.
- Booking email and confirmation ID are not written to application logs.
