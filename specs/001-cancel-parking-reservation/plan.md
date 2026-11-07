# Implementation Plan: Cancel Parking Reservation

**Branch**: `Cancel-reservation-Melenabs` | **Date**: 2026-11-07 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/001-cancel-parking-reservation/spec.md`

## Summary

Allow a fan to cancel an active reservation before its game starts using the reservation confirmation ID and booking email. Keep reservation state and available-space updates atomic in the existing in-memory store, expose the flow through the existing Razor Pages home page, and preserve the current open-spots JSON feed and listing behavior. Bind each reservation-related post using `TryUpdateModelAsync` with only its own form prefix; follow PR #6's targeted model-state cleanup pattern without adopting unrelated changes to listing, rating, or filtering behavior.

## Technical Context

**Language/Version**: C# / .NET 10

**Primary Dependencies**: ASP.NET Core Razor Pages; existing `IQcSpotMarketplace` and `IQcSpotStore` abstractions

**Storage**: Existing in-memory `InMemoryQcSpotStore`; no new persistence system

**Testing**: MSTest in `QC Spot.Tests`

**Target Platform**: ASP.NET Core web application

**Project Type**: Razor Pages web application

**Performance Goals**: Cancellation result or friendly error within the spec's 2-second normal-service target, measured from form submission until the message is visible; store lookup is over the current in-memory collections

**Constraints**: No new packages, accounts, or unrelated refactors. Email verification uses the email already saved on the reservation. Cancellation is valid only before the associated game's start. Keep unrelated work in `Index.cshtml` and `QcSpotMarketplace.cs` minimal due to open teammate PRs touching shared files.

**Scale/Scope**: One confirmation-ID/email cancellation flow, one reservation lifecycle transition, restored single-space capacity, and regression coverage for home-page form binding and the existing JSON feed.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **Code Quality**: Pass. Reuse the existing marketplace/store path, naming, and error patterns; do not broaden service responsibilities or refactor unrelated code.
- **Test-First Delivery**: Pass when implemented with focused MSTest coverage for success, incorrect email, unknown/already-canceled IDs, start-time rejection, and page-handler form binding.
- **Integration and Regression Coverage**: Pass when a page-handler test uses the real marketplace and in-memory store to submit a successful cancellation, verify confirmation, and verify restored capacity; separately verify open-list/feed availability after cancellation.
- **Consistent User Experience**: Pass when the home page uses existing validation summary and status-message patterns, with actionable friendly feedback and accessible labeled inputs.
- **Performance by Design**: Pass. The existing in-memory store lock protects each reservation operation; keep cancellation bounded to the requested reservation and associated listing/game.
- **Additional Constraints**: Pass. Continue using .NET 10 / Razor Pages, framework binding and validation, and avoid logging booking email or other unnecessary personal data.

No constitution exception is required.

## Project Structure

### Documentation (this feature)

```text
specs/001-cancel-parking-reservation/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
└── contracts/
    └── cancellation-form.md
```

### Source Code (repository root)

```text
QC Spot/
├── Models/
│   └── Reservation.cs                 # Add cancellation state
├── Pages/
│   ├── Index.cshtml                   # Add cancel form and confirmation details
│   ├── Index.cshtml.cs                # Bind reservation/cancel form prefixes
│   ├── CancellationInput.cs           # Confirmation ID and booking email
│   └── ReservationInput.cs            # Existing reservation form model
└── Services/
    ├── IQcSpotMarketplace.cs          # Add cancellation operation
    ├── IQcSpotStore.cs                # Add atomic store cancellation operation
    ├── InMemoryQcSpotStore.cs         # Validate, mark canceled, restore capacity
    └── QcSpotMarketplace.cs           # Validate/forward cancellation

QC Spot.Tests/
├── Pages/
│   ├── IndexReservationTests.cs       # Reservation handler binding regression
│   └── IndexCancellationTests.cs      # Cancellation form, integration, and feedback tests
└── Services/
    └── ReservationTests.cs            # Cancellation state, authorization, and capacity
```

**Structure Decision**: Extend the existing single ASP.NET Core project and its MSTest project. Do not add a new project or data store. Keep `OpenSpots` response shape unchanged; canceled capacity becomes visible through the existing projection/feed derived from listing availability.

## Complexity Tracking

No constitution violations or added architectural complexity.
