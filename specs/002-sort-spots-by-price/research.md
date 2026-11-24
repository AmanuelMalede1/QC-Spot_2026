# Research: Sort Parking Spots by Price

## Decision: Keep sorting rules in the marketplace service

- **Decision**: Implement ordering in `IQcSpotMarketplace` / `QcSpotMarketplace` using a `SpotSortOrder` enum.
- **Rationale**: The marketplace service already owns open-spot retrieval and distance ordering. Keeping all ordering rules there prevents the Razor Page from duplicating domain behavior and makes the rules directly unit-testable.
- **Alternatives considered**: Sorting in `IndexModel` was rejected because it couples presentation logic to marketplace rules and would make other callers use different ordering behavior. Sorting in the store was rejected because the store should manage state and capacity, not public presentation ordering.

## Decision: Preserve the parameterless projection method for the feed

- **Decision**: Keep `GetOpenSpotProjections()` unchanged and add a new overload accepting `SpotSortOrder`.
- **Rationale**: `/open-spots.json` and `OpenSpots.cshtml.cs` already depend on the parameterless method and its closest-first behavior. An overload isolates the new home-page behavior without changing the existing feed contract.
- **Alternatives considered**: Changing the existing method to accept an optional sort was rejected because it could alter feed behavior or allow a feed query value to affect an established contract. Updating `OpenSpots.cshtml.cs` was rejected because feed sorting is explicitly out of scope.

## Decision: Use a strongly typed sort enum with explicit query mappings

- **Decision**: Use `SpotSortOrder.Distance`, `SpotSortOrder.PriceLowToHigh`, and `SpotSortOrder.PriceHighToLow`, mapped from `distance`, `price-asc`, and `price-desc`.
- **Rationale**: The enum prevents string values from spreading into service logic, while explicit page-model normalization provides a safe fallback for missing or unknown query values.
- **Alternatives considered**: Passing raw strings into the service was rejected because it weakens the service contract. Binding directly to the enum was rejected because unknown query values must normalize predictably at the page boundary.

## Decision: Use deterministic multi-key ordering

- **Decision**: Price sorting uses price first, walking distance second, game start time third, and listing ID fourth. Distance sorting retains the existing closest-first projection order.
- **Rationale**: Price and distance satisfy the user-visible rule; game start time and listing ID provide stable ordering when those values are equal, preventing order changes between page loads.
- **Alternatives considered**: Relying on source order for all ties was rejected because source order is not an explicit deterministic contract. Using only listing ID was rejected because game context should precede the final identity tie-breaker.

## Decision: Use a no-JavaScript GET form with an Apply button

- **Decision**: The home page will submit the selected query value through a labeled GET form and Apply button. Reservation forms will carry the current canonical query value in a hidden field.
- **Rationale**: GET makes the selection shareable, reloadable, and browser-history friendly. A normal submit button supports keyboard users and works when JavaScript is unavailable. The hidden reservation field preserves the selection after a reservation POST.
- **Alternatives considered**: JavaScript auto-submit was rejected because it prevents the required no-JavaScript path and can trigger reloads while keyboard users move through options. Server-side session or cookie storage was rejected because the specification identifies the URL query string as the source of truth.

## Decision: Write tests before production implementation

- **Decision**: Add MSTest coverage before changing the service or page implementation.
- **Rationale**: The constitution requires test-first delivery. Tests will express service ordering, default overload/feed preservation, query normalization, reservation sort retention, and feed regression behavior.
- **Alternatives considered**: Writing implementation first was rejected because it would violate the project's non-negotiable test-first principle. Browser-only manual validation was rejected because it cannot reliably cover invalid values, tie-breakers, or the unchanged feed contract.

## Decision: Keep team filtering out of scope

- **Decision**: Do not add team filtering or combine sorting with a team filter in this feature.
- **Rationale**: Team filtering is assigned to a separate feature, and the current requirement is limited to home-page ordering.
- **Alternatives considered**: Adding an unrequested filter parameter was rejected because it expands scope and would create a new interaction and query contract without an approved specification.
