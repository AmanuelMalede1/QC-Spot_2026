# QC Spot Quickstart Validation

## Prerequisites

- .NET 10 SDK
- Visual Studio Community 2026 or an equivalent .NET development environment
- Repository checked out at the solution root

## Start locally

1. Open `QC Spot.slnx` in Visual Studio.
2. Select the `QC Spot` project as the startup project.
3. Start the project with HTTPS.
4. Open the home page and confirm the seeded upcoming home games are visible.

## Validation scenarios

### Homeowner listing

1. Enter a homeowner name, address, positive space count, walking distance, upcoming game, and non-negative price.
2. Submit the listing.
3. Confirm a success message and a new available listing.
4. Repeat with missing fields, zero spaces, negative distance, and invalid price precision.
5. Confirm field-level validation and no invalid listing creation.

### Fan reservation

1. Select an open spot and confirm the price is visible before submission.
2. Enter a name, valid email, and license plate.
3. Confirm the reservation.
4. Confirm the listing capacity and game's open count decrease.
5. Attempt to reserve a now-full listing and confirm an availability conflict message.

### Ratings

1. Use a completed reservation for a past seeded game.
2. Submit a rating from one to five stars.
3. Confirm the average and count update on the listing.
4. Attempt a second rating for the same reservation and confirm it is rejected.

### JSON feed

1. Open `/open-spots.json` from the home-page link.
2. Confirm the response is valid JSON with a `spots` collection.
3. Confirm open listings are ordered by walking distance.
4. Reserve the final space for a listing and reload the feed.
5. Confirm the full listing is absent and no private reservation data is present.

### Responsive and accessibility checks

1. Use browser device emulation for representative Android and iOS phone widths.
2. Confirm forms, cards, navigation, validation, and feed link remain usable without horizontal scrolling.
3. Navigate the primary flows using keyboard focus and confirm labels, validation messages, and status messages are understandable.

## Automated validation

From the repository root, run:

```powershell
dotnet build
 dotnet test
```

The implementation must add automated coverage for validation, page handlers, reservation capacity, ratings, feed projections, and the primary responsive/user-flow acceptance scenarios before release.

## Constitution review

- Code quality: domain rules are in shared services and page models handle request flow.
- Testing: the solution build and all automated tests pass before completion.
- UX and accessibility: forms have labels, validation summaries, status regions, responsive
  Bootstrap layouts, and mobile-width styles.
- Performance: the initial workload uses bounded in-memory projections and deterministic
  distance sorting.
- Security and observability: public feed projections omit private reservation data, forms
  use framework validation and antiforgery, and structured logs omit personal data.
- Deferred risk: in-memory data is lost on restart; durable persistence, payments, and live
  sports/weather integrations remain outside the initial implementation scope.
