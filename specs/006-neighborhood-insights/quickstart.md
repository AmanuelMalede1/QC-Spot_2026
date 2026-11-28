# Quickstart: Neighborhood Insights

## Configuration

Add the following non-secret configuration to `appsettings.json` and the development settings file:

```json
"NeighborhoodInsights": {
  "BaseUrl": "https://metro-biz-advisor-is7024-e5gcbdfqhuaddggw.mexicocentral-01.azurewebsites.net/api/history",
  "RefreshMinutes": 60,
	"TimeoutSeconds": 10
}
```

The typed client clamps or validates timeout/interval values to safe positive durations. Each eligible transient failure receives exactly one retry after a fixed 2-second delay. No API key is required.

## Automated validation scenarios

All tests use fake `HttpMessageHandler` instances and SQLite in-memory contexts. No test calls the live Metro Biz Advisor service.

1. **Successful parsing and display**
   - Return Mount Auburn and Clifton records.
   - Verify descending overall-score order, safety `33.4` for Clifton, business type, growth/overall scores, and the Metro Biz Advisor attribution.

2. **Deduplication**
   - Return two Clifton records with different casing/whitespace and timestamps of 2026-11-25 and 2026-11-27.
   - Verify only the 2026-11-27 row remains.
   - Return equal timestamps with different overall scores and verify the higher overall score remains.

3. **Malformed item tolerance**
   - Include an item with `overallScore: "abc"`, an out-of-range score, and a missing neighborhood alongside valid data.
   - Verify invalid items are skipped, valid items remain, and the log contains only a skipped count/category.

4. **Retry and timeout**
   - Return a transient 503 or 429 on the first attempt and a valid response on the second.
   - Verify at most one retry.
   - Delay the handler beyond 10 seconds and verify safe failure without retrying caller cancellation.

5. **Last-good fallback**
   - Publish a successful snapshot, then make the next refresh fail.
   - Verify the old rows remain, the page shows `Last updated {date} ET`, and no error page appears.

6. **Restart persistence**
   - Save a snapshot with SQLite-backed EF Core, create a new catalog, load it, and make the feed unavailable.
   - Verify the saved rows remain available.

7. **No snapshot state**
   - Start with empty persistence and return HTTP 503.
   - Verify the home page shows `Neighborhood insights are unavailable right now.` and the JSON endpoint returns `updatedAt: null`, `isStale: false`, and an empty `items` array.

8. **Page/API isolation**
   - Call `IndexModel.OnGet`, listing/reservation/rating handlers, sorting/team filtering, and `/neighborhood-insights.json`.
   - Verify the Metro Biz Advisor handler receives zero requests.

9. **JSON schema**
	  - Validate the endpoint envelope against `QC Spot/wwwroot/schemas/neighborhood-insights.json`.
	  - Verify metadata and displayed rows match the page projection.
   - Verify additional response/item properties, missing item fields, and scores outside 0–100 are rejected.

10. **Responsive accessibility**
   - In Chrome DevTools device mode, select Pixel 7 at `412x915` and iPhone 14 at `390x844`.
   - Verify the rendered table is inside a Bootstrap `table-responsive` container, the page has no horizontal scrolling, and only the table container can scroll if its content requires it.
   - Verify the rendered markup includes the table caption and `<th scope="col">` header cells.


11. **Regression**
	- Run the complete `QC Spot.Tests` suite to confirm listing, reservation, rating, schedule, weather, geocoding, sorting, team-filter, and open-spots behavior remains unchanged.

## Manual smoke test

1. Start the application with the configured endpoint.
2. Wait for the background refresh or invoke the worker in a controlled development test harness.
3. Open the home page and locate the `Neighborhood insights` section below `Available parking`.
4. Confirm the table is keyboard-readable, has a caption/heading and column headers, and displays the attribution timestamp in ET.
5. Open `/neighborhood-insights.json` and compare `items` with the displayed rows.
6. Stop or block the provider, refresh the application, and confirm the last-good or unavailable state is safe and the parking page still works.
