# Feature Specification: Sort Parking Spots by Price

**Feature Branch**: `Sort-Spots-by-Price-maledeat`

**Created**: 2026-11-06

**Status**: Approved

**Input**: User description: "Let fans sort the available parking spots on the home page by price. Options: Closest first (the current default), Price low to high, Price high to low. If two spots have the same price, show the closer one first. If the sort value is missing or unknown, fall back to closest first. The /open-spots.json feed must keep its current closest-first order."

## Clarifications

### Session 2026-11-06

- Q: How should the selected sort be passed and retained? → A: URL query string.
- Q: Should changing the sort apply immediately or require confirmation? → A: The fan picks an option and presses a labeled Apply button; no JavaScript is required.
- Q: When price and walking distance are both equal, what final tie-breaker should be used? → A: Game start time, then listing ID, so the order never changes between page loads.
- Q: Should `/open-spots.json` accept a sort option? → A: No; the feed is an existing contract, so this is out of scope.
- Q: How should sorting combine with team filtering? → A: It does not combine with team filtering; team filtering is a separate feature and is out of scope.
- Q: What query parameter and values represent the selected sort? → A: The `sort` query parameter uses `distance`, `price-asc`, and `price-desc`.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Sort Available Spots (Priority: P1)

As a fan browsing the home page, I want to choose how available parking spots are ordered so that I can find a spot based on proximity or price.

**Why this priority**: Sorting is the complete user-facing feature and directly helps fans compare available parking options.

**Independent Test**: With multiple available spots having different prices and distances, a fan can select each sort option and verify that the displayed order matches the selected rule.

**Acceptance Scenarios**:

1. **Given** available parking spots are shown on the home page, **When** the fan selects "Closest first", **Then** spots are displayed from shortest to longest walking distance.
2. **Given** available parking spots are shown on the home page, **When** the fan selects "Price low to high", **Then** spots are displayed from lowest price to highest price.
3. **Given** available parking spots are shown on the home page, **When** the fan selects "Price high to low", **Then** spots are displayed from highest price to lowest price.
4. **Given** two or more spots have the same price under a price sort, **When** the results are displayed, **Then** the closer spot is shown first.
5. **Given** a fan selects a sort option, **When** the page displays the results, **Then** the selected sorting choice is clearly reflected in the home-page controls.
6. **Given** a fan chooses a sort option, **When** the fan presses the labeled Apply button, **Then** the page applies the selected order, represents the choice in the URL query string, and does not require JavaScript.

---

### User Story 2 - Preserve Default and Invalid-Sort Behavior (Priority: P1)

As a fan or caller that does not provide a valid sort choice, I want the home page to use the existing closest-first order so that the default behavior remains predictable.

**Why this priority**: Preserving the current ordering prevents a missing or invalid request value from producing unexpected results.

**Independent Test**: Request the home page with no sort value and with unknown sort values, then verify that both responses use closest-first ordering.

**Acceptance Scenarios**:

1. **Given** the home page is requested without a sort value, **When** available spots are displayed, **Then** they are ordered closest-first.
2. **Given** the home page is requested with an unknown sort value, **When** available spots are displayed, **Then** they are ordered closest-first.
3. **Given** an unknown sort value is supplied, **When** the page displays its sorting controls, **Then** the controls represent closest-first as the active choice.

---

### User Story 3 - Preserve Feed Ordering (Priority: P1)

As a developer consuming the open-spots feed, I want its existing closest-first ordering to remain unchanged so that current consumers do not receive a different order because of the home-page sorting feature.

**Why this priority**: The JSON feed is an existing contract and must remain independent of home-page presentation preferences.

**Independent Test**: Request `/open-spots.json` after using each home-page sort option and verify that the feed remains closest-first in every case.

**Acceptance Scenarios**:

1. **Given** open spots exist, **When** `/open-spots.json` is requested, **Then** spots are returned in the existing closest-first order.
2. **Given** a fan has selected either price sort on the home page, **When** `/open-spots.json` is requested, **Then** the feed order remains closest-first and is not changed by the page selection.
3. **Given** no sort value or an unknown sort value is supplied to the home page, **When** `/open-spots.json` is requested, **Then** the feed still uses its existing closest-first order.
4. **Given** a sort option is supplied to `/open-spots.json`, **When** the feed is requested, **Then** the sort option is ignored and the feed remains closest-first.

---

### Edge Cases

- A missing sort value uses closest-first ordering.
- An unknown or unsupported sort value uses closest-first ordering.
- Two spots with equal prices are ordered by walking distance, with the closer spot first.
- Two spots with equal prices and equal walking distances are ordered by game start time and then listing ID, so the order does not change between page loads.
- No available spots exist; the home page continues to display its existing empty state regardless of the selected sort.
- The selected home-page sort does not alter the contents or ordering of `/open-spots.json`.
- After a fan reserves a spot, the page preserves the sort order the fan had selected.
- A selected sort is retained through the URL query string rather than server-side storage.
- The fan applies a selected sort with a labeled Apply button; the interaction works without JavaScript.
- Keyboard users can move through the sort options without triggering a reload before they submit the Apply button.
- Team filtering is out of scope for this feature; sorting does not need to combine with a team filter.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The home page MUST provide a user-visible choice for Closest first, Price low to high, and Price high to low.
- **FR-002**: The home page MUST use closest-first ordering when no sort value is provided.
- **FR-003**: The home page MUST order spots by ascending price when Price low to high is selected.
- **FR-004**: The home page MUST order spots by descending price when Price high to low is selected.
- **FR-005**: When spots have equal prices under either price sort, the home page MUST order those spots by ascending walking distance.
- **FR-006**: The home page MUST treat missing and unknown sort values as Closest first.
- **FR-007**: The home page MUST indicate which sort option is active after a sort is selected or normalized.
- **FR-008**: The `/open-spots.json` feed MUST retain its current closest-first ordering.
- **FR-009**: Home-page sorting MUST NOT change the records, ordering, or contract of the `/open-spots.json` feed.
- **FR-010**: Sorting MUST continue to display only the spots that are currently available under the existing availability rules.
- **FR-011**: Sorting MUST preserve the existing empty-state behavior when no spots are available.
- **FR-012**: The selected home-page sort MUST be passed and retained through the URL query string.
- **FR-013**: The fan MUST be able to choose a sort option and press a labeled Apply button; no JavaScript may be required to apply the selected sort.
- **FR-014**: When price and walking distance are equal, the home page MUST use game start time and then listing ID as deterministic tie-breakers.
- **FR-015**: The `/open-spots.json` feed MUST ignore any sort query value and MUST always return spots in closest-first order.
- **FR-016**: After a reservation is submitted, the home page MUST keep the fan's selected sort.
- **FR-017**: The selected home-page sort MUST use the `sort` query parameter with `distance`, `price-asc`, and `price-desc` values.

### Key Entities *(include if feature involves data)*

- **Available Parking Spot**: An open parking listing with a price per spot and walking distance used for display and ordering.
- **Home-Page Sort Choice**: The requested ordering preference: Closest first, Price low to high, or Price high to low.
- **Open-Spots Feed**: The existing public JSON collection whose closest-first ordering is an external behavior that must remain unchanged.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Fans can select any of the three sort choices and see the available spots in the corresponding order after one page interaction.
- **SC-002**: 100% of tested equal-price spot pairs are ordered by ascending walking distance.
- **SC-003**: 100% of tested missing and unknown sort values produce closest-first ordering.
- **SC-004**: 100% of feed regression tests confirm that `/open-spots.json` remains closest-first after each home-page sort choice.
- **SC-005**: Existing empty-state and availability behavior remains unchanged for all sort choices.
- **SC-006**: A fan can choose a sort option and apply it with a labeled Apply button without JavaScript, and keyboard navigation through the options does not trigger a reload before submission.
- **SC-007**: Reloading or sharing a home-page URL with a valid sort query value reproduces the same selected order.

## Assumptions

- The existing home page already displays available parking spots with walking distance and price.
- Closest-first means ascending walking distance, consistent with the current home-page behavior.
- Price comparisons use the existing displayed price values in US dollars.
- Sorting is a home-page presentation concern; the feed remains governed by its existing ordering contract.
- No new persistence, authentication, payment, or external service behavior is required for this feature.
- This feature extends FR-006 of the original `001-qc-spot-parking` specification: closest-first remains the default order, but it is no longer the only available order.
- The URL query string is the source of truth for the selected sort; server-side storage is not required.
- Team filtering is being delivered separately and is not part of this feature's scope.
