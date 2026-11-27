# Quickstart: Schedule Refresh Feature

## Local development

1. Run the application without a SQL connection to use the existing deterministic local/test store path.
2. Start the application and open the home page. The page must render from the catalog without waiting for provider requests.
3. Run the background refresh path using mocked MLB and ESPN responses in tests; do not rely on live feeds for automated tests.
4. Verify the page shows only upcoming Cincinnati home games and renders the opponent, Eastern Time start, and stadium.
5. Simulate one provider timeout or invalid payload and verify that the page still renders games from healthy providers and the last successful snapshot for the failed provider.

## Azure SQL deployment

1. Add and apply the EF Core migration that creates the normalized home-game snapshot and refresh-state tables.
2. Verify the Azure application identity can apply/read/write the schedule tables using the existing database deployment process.
3. Deploy through the existing GitHub CI/CD workflow.
4. Confirm the application starts the background refresh worker while page requests continue reading cached catalog data.
5. Verify the same provider event has the same `HomeGame.Id` before and after an application restart.

## Verification checklist

- `IHomeGameCatalog` method signatures remain unchanged.
- No page handler, page model, or Razor view performs a provider HTTP request.
- Reds request dates are computed from the current date at refresh time.
- Provider failures are isolated and structured in logs.
- Existing parking listings can still resolve their referenced game IDs.
- Relevant unit, integration, page-handler, and migration tests pass.
