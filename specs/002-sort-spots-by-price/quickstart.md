# Quickstart: Sort Parking Spots by Price

## Prerequisites

- .NET 10 SDK
- Visual Studio Community 2026 or an equivalent .NET development environment
- Repository checked out at the solution root

## Build

From the repository root:

```powershell
dotnet build "QC Spot.slnx"
```

Expected result: the solution builds successfully with no compilation errors.

## Automated tests

Run the complete test suite:

```powershell
dotnet test "QC Spot.slnx"
```

The relevant automated coverage must include:

- Service ordering for distance, price ascending, and price descending.
- Walking-distance, game-start-time, and listing-ID tie-breakers.
- Missing and unknown query values falling back to `Distance`.
- The parameterless marketplace projection and `/open-spots.json` remaining closest-first.
- Reservation submission preserving the selected sort.
- The home-page GET form and no-JavaScript Apply-button behavior.

## Manual validation

1. Open `QC Spot.slnx` in Visual Studio.
2. Select `QC Spot` as the startup project and run the application.
3. Open the home page and confirm the sort control has a labeled select with:
   - Closest first
   - Price low to high
   - Price high to low
4. Select `Price low to high` and press **Apply**. Confirm the URL contains `Sort=price-asc` or the equivalent configured query representation and the cards are ordered by price.
5. Select `Price high to low` and press **Apply**. Confirm the URL contains `Sort=price-desc` and the cards are ordered by descending price.
6. Select `Closest first` and press **Apply**. Confirm the URL contains `Sort=distance` and the cards are ordered by walking distance.
7. Use only the keyboard to focus the select, move through options, and activate **Apply**. Confirm changing the selection alone does not submit or reload the page.
8. Open a reservation form after selecting a price sort. Confirm the form contains the current sort as a hidden value, submit a valid reservation, and confirm the selected order remains active on the returned page.
9. Request `/open-spots.json` directly, including with an ignored sort query value. Confirm the feed remains closest-first and its existing response contract is unchanged.
10. Request the home page without a sort value and with an unknown value such as `Sort=unknown`. Confirm both use closest-first and the control shows **Closest first**.

## Scope checks

- Do not add a sort parameter to the JSON feed contract.
- Do not add team filtering in this feature.
- Do not add a new dependency or persistent storage.
