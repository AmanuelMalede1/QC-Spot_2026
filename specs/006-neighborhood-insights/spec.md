# Feature Specification: Neighborhood Insights

**Feature Branch**: `Neighborhood-Insights`
**Created**: 2026-11-28
**Status**: Draft
**Input**: Add neighborhood insights to QC Spot by consuming the Metro Biz Advisor IS 7024 student JSON feed.

## Clarifications

### Session 2026-11-28

- Q: Should `/neighborhood-insights.json` return an object containing metadata and an `items` array, or return the displayed rows as a top-level JSON array? → A: Return an object containing metadata and an `items` array.
- Q: When the feed returns valid records but none remain after validation, should QC Spot treat that as a successful empty snapshot or as an unavailable refresh? → A: Successful empty snapshot.
- Q: When the Metro Biz Advisor feed returns multiple valid rows for one neighborhood with the same savedAtUtc timestamp, which row should be retained? → A: Retain the row with the highest overall score.
- Q: When duplicate rows have equal savedAtUtc and equal overall score, which row should be retained? → A: Retain the first row in feed order.
- Q: What should the neighborhood insights JSON response use for updatedAt when no snapshot exists and the endpoint returns an empty items array? → A: `null`.

## User Scenarios & Testing

### User Story 1 - Help fans compare neighborhoods (Priority: P1)

As a fan, I want to see safety, growth, and overall scores for Cincinnati neighborhoods so that I can choose where to park on game day.

**Why this priority**: Neighborhood context directly supports a fan's parking decision and is the primary user value of this feature.

**Independent Test**: Provide a deterministic valid feed snapshot, open the home page, and verify that the displayed neighborhoods are ordered by overall score and show the required scores and attribution.

**Acceptance Scenarios**:

1. **Given** the feed returns Mount Auburn with overall score 77, safety score 43.5, growth score 100, and Clifton with overall score 63 and safety score 33.375, **When** I open the home page, **Then** Mount Auburn appears before Clifton and Clifton displays safety as `33.4`.
2. **Given** multiple valid neighborhoods are available, **When** the insights are displayed, **Then** they are sorted by overall score descending, ties are sorted by neighborhood name A-Z, and no more than 10 neighborhoods are shown.
3. **Given** a neighborhood row is displayed, **Then** it includes the neighborhood, business type, safety score to one decimal place, growth score, overall score, and the attribution `Data from Metro Biz Advisor (IS 7024 student project) as of {date} ET`.
4. **Given** the feed returns a valid empty array or no valid records remain after validation, **When** the home page is displayed, **Then** the Neighborhood insights section shows `No neighborhood insights are available yet.` and does not show the unavailable message.
5. **Given** the feed contains malformed records alongside valid records, **When** the snapshot is built, **Then** valid records remain available and malformed records do not prevent the page from rendering.

### User Story 2 - Help homeowners understand demand (Priority: P2)

As a homeowner, I want to see how my neighborhood scores so that I can understand demand for my parking spot.

**Why this priority**: The same neighborhood context helps hosts understand the area around their listing without changing listing behavior.

**Independent Test**: Seed a snapshot containing a homeowner's neighborhood and verify the same neighborhood score information is available on the home page without exposing additional private host data.

**Acceptance Scenarios**:

1. **Given** a valid saved neighborhood snapshot exists, **When** a homeowner opens the home page, **Then** the neighborhood insight is visible alongside the existing parking experience.
2. **Given** the feed contains duplicate rows for the same neighborhood with different timestamps, **When** the snapshot is built, **Then** only the most recent row is retained using trimmed, case-insensitive neighborhood matching.
3. **Given** the app restarts with a saved neighborhood snapshot, **When** the home page is opened before a new feed refresh completes, **Then** the saved snapshot remains available without requiring a page-time feed request.

### User Story 3 - Keep parking available during service outages (Priority: P1)

As a visitor, I want the page to keep working when the neighborhood service is unavailable so that I can still find parking.

**Why this priority**: An external student service must never prevent the core parking experience from working.

**Independent Test**: Seed a successful snapshot, make the next refresh fail, and verify the previous data remains visible with a last-updated label and no error page.

**Acceptance Scenarios**:

1. **Given** a successful snapshot exists and the next refresh times out, **When** I open the home page, **Then** the previous scores remain visible with `Last updated {date} ET` and no error is shown.
2. **Given** the app has restarted and the feed is unavailable, **When** I open the home page, **Then** the saved snapshot is displayed from persistence.
3. **Given** no snapshot exists and the feed returns HTTP 503, **When** I open the home page, **Then** I see `Neighborhood insights are unavailable right now.` and the page otherwise renders normally.
4. **Given** one feed item has an invalid score such as `overallScore: "abc"`, **When** the snapshot is built, **Then** that item is skipped, valid items remain available, and the skipped count is logged without response data.
5. **Given** a feed failure occurs after a previous snapshot was published, **When** the home page is opened, **Then** the previous data remains visible with `Last updated {date} ET`, `isStale` is true, and no error page is shown.
6. **Given** no snapshot has ever loaded and the feed is unavailable, **When** the home page is opened, **Then** I see `Neighborhood insights are unavailable right now.`, `isStale` is false, and `updatedAt` is null.

## Edge Cases

- The feed returns a valid empty array, or all records are skipped during validation: the system publishes a successful empty snapshot, shows `No neighborhood insights are available yet.`, sets `isStale` to false, and does not show the unavailable message.
- The feed returns a non-array JSON value, malformed JSON, or an HTTP error: the refresh fails safely and the previous snapshot is retained.
- The same neighborhood appears with different casing or surrounding whitespace: names are normalized for deduplication, and the most recent saved timestamp wins; equal timestamps use the highest overall score, and equal timestamps plus equal overall score keep the first feed row.
- `savedAtUtc` has no `Z` suffix: it is interpreted as UTC, then displayed in Eastern Time.
- A valid item has a missing or blank neighborhood, missing business type, non-numeric score, or score outside 0-100: that item is skipped while other valid items remain.
- Ties in overall score use trimmed neighborhood names for deterministic alphabetical ordering.
- The feed is slow: one request attempt is bounded by the configurable 10-second timeout, followed by at most one retry after a 2-second delay for eligible transient failures.
- Only one neighborhood refresh may run at a time; a refresh requested while another refresh is running is skipped without starting another provider call or overlapping persistence operation.
- The Neighborhood insights table is wrapped in a Bootstrap `table-responsive` container so only the table may scroll when necessary and the page itself never scrolls horizontally. It remains readable at Pixel 7 (`412x915`) and iPhone 14 (`390x844`) widths.
- Caller cancellation is never retried and is not converted into a service failure result.
- The feed is never called during a page request, page load, reservation, listing, rating, sorting, filtering, or open-spots JSON request.
- The JSON endpoint exposes only the displayed neighborhood insight fields and does not expose raw response bodies or private host data.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: System MUST obtain neighborhood insight records from the Metro Biz Advisor endpoint `GET https://metro-biz-advisor-is7024-e5gcbdfqhuaddggw.mexicocentral-01.azurewebsites.net/api/history`.
- **FR-002**: System MUST interpret each valid feed record as containing `id`, `neighborhood`, `businessType`, `reportedCrimes`, `buildingPermits`, `safetyScore`, `growthScore`, `overallScore`, and `savedAtUtc`.
- **FR-003**: System MUST interpret `savedAtUtc` values without a `Z` suffix as UTC instants.
- **FR-004**: System MUST skip individual records with missing or blank neighborhoods, missing business types, non-numeric required values, invalid timestamps, or scores outside the inclusive range 0-100, while retaining valid records.
- **FR-005**: System MUST deduplicate records by trimmed, case-insensitive neighborhood name and retain only the record with the most recent `savedAtUtc` value; when timestamps are equal, it MUST retain the row with the highest overall score.
- **FR-005a**: When duplicate records have equal `savedAtUtc` and equal `overallScore`, the system MUST retain the first record in feed order.
- **FR-006**: System MUST sort retained neighborhoods by overall score descending, then neighborhood name A-Z, and MUST display at most 10 records.
- **FR-007**: System MUST display a Neighborhood insights section below Available parking on the home page using accessible HTML and CSS. The section MUST have a heading, the table MUST have a caption, every table header MUST use a `<th scope="col">` cell, and the empty, unavailable, and stale messages MUST use `role="status"` so screen readers announce them. The table MUST be wrapped in a Bootstrap `table-responsive` container. Automated tests MUST check rendered markup only for the `table-responsive` wrapper, caption, and `<th scope="col">` headers. Page overflow MUST be checked manually in Chrome DevTools device mode at Pixel 7 (`412x915`) and iPhone 14 (`390x844`); only the table may scroll and the page MUST NOT scroll horizontally. No new package is required for this validation. The table MUST remain readable at both phone widths.
- **FR-008**: Each displayed insight MUST include neighborhood, business type, safety score formatted to one decimal place, growth score, overall score, and the required Metro Biz Advisor attribution with the data timestamp in Eastern Time.
- **FR-009**: System MUST refresh neighborhood data in a background process every 60 minutes by default, with a configurable refresh interval, and MUST NOT call the feed during a page request.
- **FR-010**: System MUST load the last persisted good snapshot before the first background refresh so saved data remains available after restart.
- **FR-011**: System MUST persist the latest deduplicated snapshot in the existing application database using an additive schema change, without replacing existing listing, reservation, rating, schedule, weather, geocoding, sorting, team-filter, or open-spots behavior.
- **FR-011a**: After a successful refresh is normalized, the system MUST publish the snapshot to in-memory state before attempting to save it; the published snapshot MUST remain visible to page and JSON reads if saving fails.
- **FR-012**: When refresh fails because of timeout, non-success HTTP status, invalid JSON, or an invalid top-level shape, the system MUST retain and show the last good snapshot with `Last updated {date} ET`.
- **FR-013**: When no snapshot has ever loaded, the system MUST show `Neighborhood insights are unavailable right now.`, set `isStale` to false with `updatedAt` null, and MUST NOT show an unhandled error page. When a valid empty snapshot has loaded, the system MUST show `No neighborhood insights are available yet.` and set `isStale` to false.
- **FR-013a**: The system MUST set `isStale` to false for current and valid-empty snapshots, true only when showing last-good data after a failed refresh, and false with `updatedAt` null when no snapshot exists.
- **FR-013b**: The system MUST allow only one refresh to run at a time; a refresh started while another is running MUST be skipped.
- **FR-014**: System MUST use a configurable 10-second feed timeout by default and retry at most once for transient 5xx, 408, 429, timeout, or network failures, waiting exactly 2 seconds before the retry; caller cancellation MUST NOT be retried.
- **FR-015**: Feed base URL, refresh interval, and timeout MUST be configurable under the `NeighborhoodInsights` configuration section; no API key is required.
- **FR-016**: Logs MUST contain only safe fields: provider name, attempt, event category, error category, skipped-item count, and status code where applicable. The system MUST emit distinct structured log events for refresh attempted, refresh succeeded, stale data retained, data unavailable, and snapshot save failed. Logs MUST NOT contain response bodies, request URLs, exception messages, credentials, tokens, or personal data.
- **FR-017**: System MUST expose `GET /neighborhood-insights.json` containing an object with `updatedAt`, `isStale`, and an `items` array of the displayed neighborhood insight rows; `updatedAt` MUST be `null` when no snapshot exists; `isStale` MUST follow FR-013a; and the system MUST provide the JSON Schema at `QC Spot/wwwroot/schemas/neighborhood-insights.json` documenting the response.
- **FR-018**: The JSON Schema MUST disallow additional properties at the response and item levels, require every item field, and constrain safety, growth, and overall scores to the inclusive range 0-100.

### Key Entities

- **Neighborhood insight**: A validated neighborhood record containing the normalized display identity, business type, reported crimes, building permits, safety score, growth score, overall score, and UTC observation timestamp.
- **Neighborhood snapshot**: The latest successfully validated, deduplicated collection of neighborhood insights plus its refresh/data timestamp and availability state.
- **Neighborhood insight JSON response**: An object containing `updatedAt`, `isStale`, and an `items` array containing the same privacy-safe displayed insight rows.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: The home page displays the correct sorted and deduplicated neighborhood snapshot, including the required score formatting, in 100% of deterministic acceptance scenarios.
- **SC-002**: The home page makes zero neighborhood-feed requests during page requests, reservations, listings, ratings, sorting, team filtering, and open-spots JSON requests.
- **SC-003**: A successful snapshot remains visible after a simulated refresh failure and after an application restart with persisted data available.
- **SC-004**: With no saved snapshot and an unavailable feed, the home page renders the unavailable message without an unhandled error in 100% of tested failure scenarios.
- **SC-005**: Each refresh attempt completes within the configured 10-second timeout per attempt, and transient failures receive no more than one retry.
- **SC-005a**: A transient failure waits 2 seconds before its single retry, and concurrent refresh requests produce no overlapping refresh execution.
- **SC-006**: Invalid individual records never prevent valid records from appearing, and every skipped-record test logs only the count and safe error category.
- **SC-007**: The neighborhood JSON endpoint returns the same displayed rows and conforms to the checked-in JSON Schema without initiating a live feed request.
- **SC-007a**: The JSON response represents current and valid-empty snapshots with `isStale: false`, failed-refresh fallback with `isStale: true`, and no snapshot with `updatedAt: null` and `isStale: false`; its schema rejects additional properties, missing item fields, and scores outside 0-100.
- **SC-008**: Existing listing, reservation, rating, schedule, weather, team-filter, sorting, and open-spots behavior remains passing in the complete regression test suite.

## Assumptions

- The Metro Biz Advisor service is reachable without an API key and its `/api/history` response is the source of truth for neighborhood observations.
- Eastern Time display follows the existing application time-formatting conventions, including daylight-saving transitions.
- The first refresh is performed by the background service after it loads persisted data; page requests never wait for or trigger a refresh.
- A successful refresh with zero valid records is a valid empty snapshot; `No neighborhood insights are available yet.` is used for that state, while `Neighborhood insights are unavailable right now.` is used only when no snapshot has ever loaded.
- Existing Azure SQL and SQLite test infrastructure will be reused, with no new package dependency.
- The JSON response and schema may include snapshot metadata needed to represent attribution and update state, while the row data remains limited to displayed insight fields.
- Authentication, host-specific dashboard redesign, neighborhood maps, photos, and changes to existing parking features are out of scope.
