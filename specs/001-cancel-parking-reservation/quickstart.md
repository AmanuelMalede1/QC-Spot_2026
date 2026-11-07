# Quickstart: Cancel Parking Reservation

## Prerequisites

- .NET 10 SDK
- Repository packages restored for `QC Spot` and `QC Spot.Tests`

## Automated validation

Run the cancellation unit and page-handler tests:

```bash
dotnet test "QC Spot.Tests/QC Spot.Tests.csproj" --filter "FullyQualifiedName~ReservationTests|FullyQualifiedName~IndexReservationTests|FullyQualifiedName~IndexCancellationTests"
```

Run the full test project and application build:

```bash
dotnet test "QC Spot.Tests/QC Spot.Tests.csproj"
dotnet build "QC Spot/QC Spot.csproj"
```

Expected outcomes:

- `SuccessfulCancellationRestoresSpaceCount` and the successful `IndexModel` cancellation-handler test confirm a valid confirmation ID and matching booking email cancel an active reservation, show confirmation, and restore one available space.
- `CancellationWithWrongEmailRejected`, `UnknownReservationIdRejected`, `AlreadyCanceledReservationRejectedWithoutRestoringCapacityAgain`, and `CancellationAfterGameStartRejected` confirm rejected actions do not change availability.
- Reservation and cancellation handlers bind only their own prefixed form data.
- The open-spots page and JSON feed reflect the same restored availability; existing team filtering and sorting remain unchanged.

## Manual flow

1. Start the application with `dotnet run --project "QC Spot/QC Spot.csproj"`.
2. Create a listing for an upcoming game and reserve one space using a fan name, email, and license plate.
3. Confirm the reservation result displays its confirmation ID. Use that ID and the same booking email in the cancellation form.
4. Confirm a success message is shown, then verify the listing's available-space count is restored on the home page.
5. Open `/OpenSpots` and verify the corresponding spot and space count are present in the JSON feed.
6. Retry with a wrong email, unknown ID, and already-canceled ID; confirm friendly errors and unchanged capacity. To verify the start-time boundary in an isolated test, set the seeded game's `Start` to a past timestamp before submitting cancellation.
7. Measure the time from submitting the cancellation form until its confirmation or friendly error becomes visible; under normal service conditions it should be within 2 seconds.

Refer to [data-model.md](data-model.md) for reservation state and capacity invariants and [contracts/cancellation-form.md](contracts/cancellation-form.md) for the page interaction contract.
