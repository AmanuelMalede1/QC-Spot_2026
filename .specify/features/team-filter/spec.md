# Feature Specification: Filter Parking Spots by Team

**Feature Branch**: `Filter-spots-by-team-bampohka`
**Created**: 2026-11-04
**Status**: Draft
**Input**: User description: "Filter parking spots by team. On the home page, above the Available parking, closest first list, add a dropdown where fans can choose All teams, Bengals, Reds, or FC Cincinnati. When a fan chooses a team, the list should only show open parking spots for that team's upcoming home games, still sorted closest first. Choosing All teams should show every open spot, which is how the page works today. The selected team should stay selected after the page reloads, for example by keeping it in the page URL. If no open spots match the selected team, the page should show a friendly message such as No open spots for this team yet. The upcoming games section, reservation form, listing form, rating form, and JSON feed page should keep working exactly as they do now. The dropdown must have a visible label and work on Android and iOS phones. This application should be able to run locally in Visual Studio 2026, and will be deployed and run in Azure."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Find parking for a selected team (Priority: P1)

As a fan attending an upcoming Bengals, Reds, or FC Cincinnati home game, I want to filter available parking spots by team so that I can quickly find parking relevant to the game I plan to attend.

**Why this priority**: Finding a suitable open parking spot is the primary purpose of the feature, and team-specific filtering directly reduces the effort required for fans attending a particular team’s game.

**Independent Test**: With open spots associated with multiple teams, select each team from the home-page filter and verify that only open spots for the selected team’s upcoming home games are shown, in closest-first order.

**Acceptance Scenarios**:

1. **Given** the home page has open spots for upcoming home games for multiple teams, **When** a fan selects Bengals, Reds, or FC Cincinnati, **Then** the available parking list shows only open spots associated with upcoming home games for that team and remains sorted closest first.
2. **Given** the home page has open spots for the selected team, **When** the fan views the filtered list, **Then** the existing parking spot information and actions remain available as they are for the unfiltered list.
3. **Given** the selected team has no open spots for its upcoming home games, **When** the fan views the filtered list, **Then** the page shows a friendly message such as “No open spots for this team yet.”

---

### User Story 2 - View all available parking (Priority: P1)

As a fan who has not chosen a team or wants to compare all options, I want an All teams choice that shows every open parking spot as it does today.

**Why this priority**: Preserving the current default experience ensures existing fans can continue to find parking without adopting the new filter.

**Independent Test**: Load the home page with the All teams choice selected and verify that every open parking spot is displayed in closest-first order.

**Acceptance Scenarios**:

1. **Given** the home page is loaded without a team filter, **When** the fan views available parking, **Then** All teams is selected and every open parking spot is shown in closest-first order.
2. **Given** a team filter is selected, **When** the fan chooses All teams, **Then** the list returns to every open parking spot in closest-first order.

---

### User Story 3 - Keep and use the selected filter on mobile (Priority: P2)

As a fan using an Android or iOS phone, I want a clearly labeled, usable team selector and a shareable/reloadable filtered page so that my selected team remains in effect when the page reloads.

**Why this priority**: Fans commonly access parking information on phones, and preserving the selection prevents confusion or repeated filtering after a reload or navigation.

**Independent Test**: On an Android or iOS phone, select a team, reload the page, and verify that the visible selection and filtered results remain unchanged.

**Acceptance Scenarios**:

1. **Given** a fan has selected a team, **When** the page reloads, **Then** the same team remains selected and the results remain filtered for that team.
2. **Given** a fan opens a home-page URL containing a valid team selection, **When** the page loads, **Then** that team is selected and its filtered open spots are displayed.
3. **Given** a fan views the selector on an Android or iOS phone, **When** the fan attempts to choose a team, **Then** the selector has a visible label and can be operated using the phone’s standard touch controls without requiring a desktop-only interaction.

---

### User Story 4 - Continue using unaffected features (Priority: P2)

As a fan or parking-spot user, I want the team filter to leave existing application areas unchanged so that I can continue using the rest of the application normally.

**Why this priority**: The new filter is limited to the home-page available-parking list and must not regress established journeys.

**Independent Test**: Exercise the upcoming games section, reservation form, listing form, rating form, and JSON feed page after using the filter, and verify that each behaves as it did before the feature.

**Acceptance Scenarios**:

1. **Given** a fan has used any team filter, **When** the fan views the upcoming games section, **Then** upcoming games continue to be shown and behave as before.
2. **Given** a user has used any team filter, **When** the user uses the reservation form, listing form, rating form, or JSON feed page, **Then** each feature continues to work exactly as it did before the team filter.

---

### Edge Cases

- If there are no open spots for any team, the home page shows the existing appropriate empty state; selecting a team does not produce an error.
- If a selected team has upcoming home games but no open spots, the page shows “No open spots for this team yet.” rather than an empty or misleading list.
- If a team selection is missing, blank, or not one of All teams, Bengals, Reds, or FC Cincinnati, the page treats it as All teams and displays every open spot in closest-first order.
- Spots associated with games that are no longer upcoming are not included in a team-filtered result.
- Filtering must preserve closest-first ordering among all matching open spots, including spots at the same distance using the application’s existing tie behavior.
- The filter must remain usable at phone viewport sizes and must not obscure or prevent access to the parking list.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The home page MUST provide a team selector above the “Available parking, closest first” list.
- **FR-002**: The team selector MUST have a visible label that identifies its purpose.
- **FR-003**: The team selector MUST offer exactly these choices: All teams, Bengals, Reds, and FC Cincinnati.
- **FR-004**: The home page MUST default to All teams when no team selection is provided.
- **FR-005**: When a fan selects Bengals, Reds, or FC Cincinnati, the system MUST show only open parking spots associated with that team’s upcoming home games.
- **FR-006**: Filtered parking spots MUST remain sorted closest first using the existing distance ordering.
- **FR-007**: When All teams is selected, the system MUST show every open parking spot, preserving the current home-page behavior and closest-first ordering.
- **FR-008**: The selected team MUST be represented in the home-page URL so that reloading or reopening that URL restores the same selection and filtered results.
- **FR-009**: If no open parking spots match a selected team, the home page MUST show a friendly message such as “No open spots for this team yet.”
- **FR-010**: An absent, blank, or unsupported team selection MUST be handled safely as All teams without an error being shown to the fan.
- **FR-011**: The selector and filtered list MUST be usable on Android and iOS phones with touch interaction and responsive presentation.
- **FR-012**: The upcoming games section MUST continue to work as it does currently and MUST not be changed by the team filter.
- **FR-013**: The reservation form, listing form, rating form, and JSON feed page MUST continue to work exactly as they do currently.
- **FR-014**: Team filtering MUST consider only games that are upcoming at the time the home page results are generated.
- **FR-015**: The feature MUST remain compatible with local execution in Visual Studio 2026 and deployment and execution in Azure.
- **FR-016**: The feature MUST provide automated coverage for the default All teams behavior, each team-specific result set, closest-first ordering, URL persistence, no-match messaging, invalid selection handling, mobile-usable labeled selection, and regression coverage for unaffected application areas.

### Key Entities *(include if feature involves data)*

- **Team**: One of the supported home-game teams: Bengals, Reds, or FC Cincinnati, plus the All teams selection used to request an unfiltered view.
- **Upcoming home game**: A scheduled home event for a supported team that is still upcoming when results are generated.
- **Open parking spot**: A parking listing that is currently available for reservation and may be associated with an upcoming home game.
- **Team filter selection**: The fan’s current team choice, represented in the home-page URL and used to determine which open spots are displayed.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: In acceptance testing, 100% of valid team selections show only open spots associated with the selected team’s upcoming home games, with zero spots from other teams included.
- **SC-002**: In acceptance testing, 100% of displayed filtered and unfiltered parking results retain closest-first ordering.
- **SC-003**: A fan can select a team and see the corresponding filtered list within 3 seconds under normal local or Azure-hosted conditions for the current application’s supported data volume.
- **SC-004**: In at least 95% of reload tests, reopening or reloading a URL created after selecting a team restores the same selection and filtered results without another user action.
- **SC-005**: On representative Android and iOS phone browsers, 100% of test users can identify the labeled selector, choose each available option, and view the resulting list without horizontal scrolling or overlapping controls.
- **SC-006**: Regression testing records zero new failures in the upcoming games section, reservation form, listing form, rating form, and JSON feed page.
- **SC-007**: When a selected team has no matching open spots, 100% of test cases display the specified friendly no-match message instead of a blank or error state.

## Assumptions

- Fans can view the home page and existing parking information without a new account or permission introduced by this feature.
- All teams is the default selection and represents the current unfiltered home-page behavior.
- The existing application data identifies a parking spot’s associated home game and team, and existing distance ordering is authoritative.
- “Upcoming” uses the application’s existing definition of an upcoming game; this feature does not introduce a new timezone or scheduling rule.
- The team selector uses the platform’s standard selection interaction so it remains usable on Android and iOS phones.
- The feature is limited to filtering the home-page available-parking list; it does not add team filtering to the upcoming games section, forms, or JSON feed.
- Local Visual Studio 2026 execution and Azure deployment use the application’s existing supported configuration and data services.
