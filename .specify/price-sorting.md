# Parking Spot Sorting by Price

## Feature

Fans can sort available parking spots on the home page using these options:

1. **Closest first** — the default order.
2. **Price low to high**.
3. **Price high to low**.

When two spots have the same price, the closer spot is shown first. Missing or unknown sort values fall back to closest-first.

The `/open-spots.json` feed remains unchanged and continues to return spots in closest-first order.

## Implementation

- `QC Spot/Pages/Index.cshtml.cs`
  - Added the supported sort values.
  - Added GET binding for the selected sort.
  - Normalized missing and unknown values to closest-first.
  - Applied price sorting only to the home-page projections.
  - Applied walking distance as the price tie-breaker.
- `QC Spot/Pages/Index.cshtml`
  - Added an accessible GET sort selector.
  - Added the three user-facing sort labels.
- `QC Spot/Pages/OpenSpots.cshtml.cs`
  - No changes; the feed remains closest-first.

## Tests

Added coverage for:

- Closest-first default ordering.
- Price low-to-high ordering.
- Price high-to-low ordering.
- Walking-distance tie-breaking.
- Unknown sort fallback.
- Feed ordering remaining closest-first.

## Validation

- Targeted page and feed tests: passed.
- Full solution build: passed.
- `git diff --check`: passed.
