# Feature Specification: Real Cincinnati Home Game Schedules

**Feature Branch**: `Game-Schedules-maledeat`  
**Created**: 2026-11-04  
**Status**: Draft  
**Input**: User description: "Replace the seeded game list with real Cincinnati Reds, Cincinnati Bengals, and FC Cincinnati home-game feeds."

## Clarifications

### Session 2026-11-04

- Q: When a schedule provider is unavailable, should the application display previously successful games from that provider? → A: Retain and display the most recent successful results for that provider, filtering out games that are no longer upcoming.
- Q: How should existing seeded game identifiers and games removed or changed by providers be handled? → A: Retain every game referenced by a parking listing; never hard-delete games; mark removed or canceled games inactive; update rescheduled games in place.
- Q: How should provider responses, caching, refresh limits, and presentation be defined? → A: Use Eastern Time for the Reds date window; accept valid empty responses as replacements; retain prior snapshots on failures; deduplicate by provider ID; use 10-second requests with one retry and a 15-minute refresh interval; label results older than 24 hours stale.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - View upcoming Cincinnati home games (Priority: P1)

As a visitor to the home page, I want to see upcoming home games for Cincinnati sports teams so that I can find games for which parking may be relevant.

**Why this priority**: Showing accurate upcoming home games is the primary purpose of replacing the seeded game list.

**Independent Test**: Provide representative responses from all three schedule sources and verify that the home page displays only qualifying upcoming home games with the required details.

**Acceptance Scenarios**:

1. **Given** the schedule sources contain future Cincinnati Reds games, **When** a game is at Great American Ball Park, **Then** the home page shows it with the Reds, opponent, Eastern Time start date and time, and stadium.
2. **Given** the schedule sources contain future Cincinnati Bengals and FC Cincinnati events, **When** Cincinnati is the home competitor, **Then** the home page shows the event with the applicable team, opponent, Eastern Time start date and time, and venue.
3. **Given** a schedule source contains an away game or a game in the past, **When** the home page loads, **Then** that game is not displayed.

---

### User Story 2 - Preserve game identity for parking listings (Priority: P1)

As a user with saved parking listings, I want a game to retain the same identifier across application restarts so that my saved listings continue to refer to the correct game.

**Why this priority**: Changing identifiers would orphan existing parking listings and compromise core application data.

**Independent Test**: Load the same source event during two separate application runs and compare the game identifier used by saved parking listings.

**Acceptance Scenarios**:

1. **Given** a source game has a stable source identifier, **When** the application loads it during multiple runs, **Then** the application uses the same game identifier each time.
2. **Given** two different schedule sources happen to use the same source identifier, **When** both games are loaded, **Then** each game remains uniquely identifiable without changing its identity between runs.

---

### User Story 3 - Continue serving available schedules (Priority: P1)

As a visitor, I want the home page to remain usable when one schedule provider is unavailable so that I can still see games from the providers that responded.

**Why this priority**: A temporary provider outage should not prevent access to otherwise available game information.

**Independent Test**: Make one schedule request fail while returning valid data from the other two sources and verify that the page still loads with the available games.

**Acceptance Scenarios**:

1. **Given** one schedule source cannot be reached, **When** the home page loads, **Then** the page still loads and displays games from the reachable sources.
2. **Given** all schedule sources cannot be reached, **When** the home page loads, **Then** the page still loads with no newly retrieved games and without exposing technical error details to the visitor.

### Edge Cases

- A Reds game must be excluded unless its venue is exactly Great American Ball Park.
- An ESPN event must be excluded unless Cincinnati's competitor is marked as the home competitor.
- A source returns no games, an empty schedule, malformed data, or an event without a required identifier, date, opponent, or venue.
- A game begins exactly at the current time or crosses a daylight-saving-time boundary when displayed in Eastern Time.
- The same source game appears more than once in a provider response.
- A provider returns an HTTP error, times out, or returns data that cannot be interpreted while other providers remain available.
- A provider is unavailable after a successful retrieval; its most recent successful results remain eligible for display while they are still upcoming.
- A valid schema-conforming response with zero events replaces that provider's active snapshot; a failed request, timeout, non-2xx response, or invalid schema leaves the previous snapshot active.
- Duplicate events are deduplicated by provider event ID; malformed individual records are skipped and logged without invalidating the complete response.
- Previously successful games are retained until their start time has passed; results older than 24 hours are labeled stale.
- A game that disappears from a later successful snapshot or is reported canceled is marked inactive rather than deleted. A postponed game that is rescheduled is updated in place.
- A Reds event is accepted only when it has exactly two competitors and exactly one is the Cincinnati Reds; the other competitor is the opponent. Events with missing, extra, or unidentifiable competitors are discarded and logged.
- An ESPN event is accepted only when it has exactly two competitors and exactly one is the applicable Cincinnati team; the other competitor is the opponent. Events with missing, extra, or unidentifiable competitors are discarded and logged.
- A source identifier is numeric in one provider and textual in another; identity must remain stable and unambiguous.
- The 60-day Reds date window crosses a month or year boundary.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The system MUST replace the seeded game list used by the home page with schedule data from the Cincinnati Reds, Cincinnati Bengals, and FC Cincinnati schedule sources.
- **FR-002**: The system MUST request the Cincinnati Reds regular-season schedule for MLB team 113 using a start date equal to the current date and an end date 60 calendar days after the current date; these dates MUST be calculated at runtime and MUST NOT be hard-coded.
- **FR-003**: The system MUST treat a Reds schedule entry as a home game only when its venue name is Great American Ball Park.
- **FR-004**: The system MUST read Cincinnati Bengals schedule events from the specified ESPN schedule source and MUST treat an event as a home game when Cincinnati's competitor is marked home.
- **FR-005**: The system MUST read FC Cincinnati schedule events from the specified ESPN schedule source and MUST treat an event as a home game when Cincinnati's competitor is marked home.
- **FR-006**: The system MUST identify Reds games using the provider's `gamePk` value and ESPN games using the provider's `id` value.
- **FR-007**: The system MUST preserve a deterministic, stable game identifier for each source game across application restarts, and saved parking listings MUST continue to resolve to that identifier.
- **FR-008**: The system MUST prevent identifier collisions between games from different schedule sources while preserving the same identifier for the same source game.
- **FR-009**: The home page MUST show only games whose start time is strictly greater than the current time and whose status is active and home.
- **FR-010**: For every displayed game, the home page MUST show the team, opponent, game date and time in Eastern Time, stadium, and home status.
- **FR-011**: A Reds event MUST be accepted only when exactly two competitors are present and exactly one is the Cincinnati Reds; the other competitor MUST be the opponent. ESPN events MUST use the same exactly-two-competitor rule with the applicable Cincinnati team. Records with missing, extra, or unidentifiable competitors MUST be discarded and logged.
- **FR-012**: A valid, schema-conforming response with zero events MUST replace that provider's active snapshot. A failed request, timeout, non-2xx response, or response that does not match the expected schema MUST leave the previous snapshot active.
- **FR-013**: The system MUST handle unavailable or invalid schedule data without exposing provider URLs, stack traces, credentials, or other technical details to visitors. Malformed individual records MUST be skipped and logged without failing the complete valid response.
- **FR-014**: Each provider request MUST time out after 10 seconds and MAY be retried once. Each provider MUST be refreshed no more than once every 15 minutes. Page requests MUST never wait for provider retrieval and MUST be served from persisted snapshots.
- **FR-015**: The system MUST use cancellation-aware requests and structured diagnostic logging for provider failures without logging credentials, tokens, or unnecessary personal data.
- **FR-016**: The system MUST deduplicate events by provider event identifier.
- **FR-017**: Games MUST never be hard-deleted. A game referenced by any parking listing MUST remain available for parking-listing lookup even when inactive.
- **FR-018**: A game missing from a later successful provider snapshot or reported canceled MUST be marked inactive and hidden from the upcoming-games list. A postponed game that is rescheduled MUST be updated in place with its latest provider start time, venue, and home/away status while preserving its internal game ID.
- **FR-019**: Successful refreshes MUST upsert games by provider event identifier, preserving the internal game ID while updating provider-supplied venue, start time, and home/away values.
- **FR-020**: Existing seeded game IDs MUST be retained. The expected legacy state is that seeded games may already be referenced by parking listings; no parking-listing data migration is required.
- **FR-021**: The system MUST persist provider snapshots in Azure SQL so they survive application restarts and deployments.
- **FR-022**: The system MUST retain previously successful provider results until each game's start time has passed and MUST label provider results older than 24 hours as stale.
- **FR-023**: The page MUST use semantic HTML for game cards, display times in the format `Sat, Apr 4 · 7:10 PM ET`, and remain usable at a viewport width of 375px. Localization is out of scope.
- **FR-024**: The game schedule page MUST respond in under 2 seconds at the 95th percentile with persisted snapshots available, measured server-side under normal load.

### Key Entities *(include if feature involves data)*

- **Scheduled Game**: An upcoming home sporting event with a stable application identifier, team, opponent, start time, stadium, and source.
- **Schedule Source**: One of the Reds MLB feed, Bengals ESPN feed, or FC Cincinnati ESPN feed from which game data is retrieved, including its last successful refresh time and stale status.
- **Parking Listing Reference**: An existing saved reference to a scheduled game's stable identifier.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: On a successful load, 100% of displayed games are upcoming home games from one of the three supported Cincinnati teams.
- **SC-002**: 100% of displayed games include team, opponent, Eastern Time date and time, and stadium; no displayed game has a missing required field.
- **SC-003**: A schedule source outage does not prevent the home page from rendering when at least one other source provides valid data.
- **SC-004**: The same provider game produces the same application identifier across repeated loads and application restarts, with zero identifier changes for unchanged source identifiers.
- **SC-005**: With persisted snapshots available, the game schedule page responds in under 2 seconds at the 95th percentile, measured server-side under normal load.
- **SC-006**: Every displayed game card includes the opponent, date and time in Eastern Time, venue, and home/away status.

## Assumptions

- The existing home page and parking-listing data model provide the user-facing context and reference point for scheduled game identifiers.
- Provider responses are accessed over HTTPS and may change shape; missing required fields are treated as invalid records rather than displayed.
- Eastern Time means the applicable America/New_York local time, including daylight-saving rules.
- The current date and the inclusive 60-day Reds interval are calculated in Eastern Time (`America/New_York`) when the request is created.
- The ESPN event data identifies Cincinnati and its opponent through exactly two competitors and identifies the venue through `competitions[].venue.fullName`.
- Provider snapshots are persisted in Azure SQL and survive application restarts and deployments; previously successful games remain retained until their start time has passed.
- A provider result older than 24 hours is labeled stale, but its still-upcoming games remain eligible for display.
- Existing seeded games exist and may be referenced by parking listings; no parking-listing data migration is required.
- This feature does not add new teams, non-home games, historical games, or a provider administration interface.

## External Schedule Sources

- Cincinnati Reds: `https://statsapi.mlb.com/api/v1/schedule?sportId=1&teamId=113&startDate={today}&endDate={today plus 60 days}&gameType=R`; games are under `dates[].games[]`, with `gamePk`, `gameDate`, and `venue.name`.
- Cincinnati Bengals: `https://site.api.espn.com/apis/site/v2/sports/football/nfl/teams/cin/schedule`; events are under `events[]`, with `id`, `date`, and `competitions[].venue.fullName`.
- FC Cincinnati: `https://site.api.espn.com/apis/site/v2/sports/soccer/usa.1/teams/18267/schedule`; events are under `events[]`, with `id`, `date`, and `competitions[].venue.fullName`.

## Out of Scope

- Editing or manually entering provider schedules.
- Displaying away, completed, canceled, or historical games on the home page.
- Changing the parking-listing workflow beyond preserving its game references.
- Adding live scores, standings, ticketing, or notifications.
- Localization beyond Eastern Time presentation.
