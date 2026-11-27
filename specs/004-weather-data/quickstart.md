# Quickstart: Game-Time Weather Data

## Prerequisites

- .NET 10 SDK and Visual Studio 2026
- Existing `QC Spot.slnx`
- Azure SQL connection string configured outside source control for persistence verification
- Non-secret weather User-Agent settings configured with an application name and contact

## Deterministic verification

1. Start from the `Weather-Data-maledeat` branch.
2. Use a mocked weather.gov HTTP handler returning two periods:
   - one containing a game start with probability `21`, expecting `Bring rain gear for the game`;
   - one containing another game start with probability `20`, expecting `No rain expected at game time`.
3. Assert every request contains a non-empty `User-Agent` with the configured application name and contact.
4. Return a period with an exact end boundary and verify it is not selected for a game beginning at that boundary; verify the next containing period is selected.
5. Return malformed JSON or omit required fields and verify game and parking cards still render with `Forecast available closer to game day` when no retained snapshot exists.
6. Perform a successful refresh, create a new catalog/read-model instance, and verify Azure SQL reloads the same weather record by the same `HomeGame.Id`.
7. Force a failed refresh after a successful refresh and verify the prior weather record remains visible.
8. Verify a game outside all periods never displays seeded weather values.
9. Verify the home page does not invoke the weather HTTP handler during `OnGet`.
10. Run the existing parking, reservation, rating, sorting, schedule, and weather test suites.

## Deployment checks

- Configure the Azure SQL connection string through the deployment environment.
- Configure the weather application name/contact through deployment configuration.
- Apply the EF migration for weather snapshot tables using the existing startup migration/deployment process.
- Confirm the application identity can read/write the weather snapshot and refresh-state tables.
