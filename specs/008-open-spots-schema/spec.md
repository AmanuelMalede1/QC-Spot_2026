# Feature Specification: Open Spots JSON Schema

**Feature Branch**: `Open-Spots-Schema-maledeat`

**Created**: 2026-11-29

**Status**: Draft

**Input**: User description: "Add a JSON Schema for the /open-spots.json feed so QC Spot fully meets IS 7024 grade sheet item 8 ('Produce data via REST/JSON, along with an OpenAPI or JSON Schema file'). The neighborhood insights feed already has a schema; the main open-spots feed does not. Do it on its own branch with every Spec Kit step except the constitution, stay in line with constitution.md, and don't break anything."

## Clarifications

### Session 2026-11-29

- Q: Should the feed change to make the schema nicer (for example, send `team` as a name instead of a number)? → A: No. The schema documents the feed exactly as it is served today. Other groups may already consume it, and feature 007 FR-015 says the feed must not change.
- Q: How strict should the schema be about unknown fields? → A: Strict (`additionalProperties: false` at every level), like the neighborhood insights schema, so any field added to or removed from the feed is caught by a test instead of silently drifting.
- Q: Where should developers find the schema? → A: Served next to the existing schema at `/schemas/open-spots.json`, linked under "For developers" in the site footer, and listed in the README.
- Q: Should a schema-validation package be added? → A: Initially no; the first version used a small in-test checker. **Revised after code review (2026-11-29):** use JsonSchema.Net in the test project only, because a partial checker silently skips keywords it doesn't know (see research R2). No new runtime dependency.
- Q: What is the valid range for `averageRating`? → A: 1 to 5. The schema enforces both `minimum: 1` and `maximum: 5` (from code review; the first version enforced only the minimum).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Understand the open-spots feed without reading code (Priority: P1)

As a developer from another group who wants to show QC Spot parking in their own app, I want a published JSON Schema for `/open-spots.json`, so I know every field, its type, and which values can be null.

**Why this priority**: It is the missing half of grade sheet item 8 for the app's main feed, and it is what another group needs in order to consume QC Spot.

**Independent Test**: Open `/schemas/open-spots.json` and confirm it is a valid JSON Schema (draft 2020-12) that describes the feed's top-level object, each spot, its game, and its weather.

**Acceptance Scenarios**:

1. **Given** the site is running, **When** I request `/schemas/open-spots.json`, **Then** I get a JSON Schema document with `$schema` set to draft 2020-12, a title, and a description.
2. **Given** the schema, **When** I read a spot's properties, **Then** each one has a type and a short description, and nullable fields (`weather`, `averageRating`, and the optional weather fields) allow `null`.
3. **Given** the schema, **When** I read `game.team`, **Then** it lists the allowed values 0, 1 and 2 and explains that they mean Bengals, Reds and FC Cincinnati.

---

### User Story 2 - Keep the schema honest (Priority: P1)

As the QC Spot team, we want an automated test that fails if the feed and its schema ever disagree, so the documentation can't go stale.

**Why this priority**: A schema that doesn't match the real output is worse than none (constitution principles II and III).

**Independent Test**: Run the test suite; the schema tests serialize real feed responses the way the app does and check them against the schema file.

**Acceptance Scenarios**:

1. **Given** an empty marketplace, **When** the feed is generated, **Then** `{"spots": []}` matches the schema.
2. **Given** open spots with and without weather, with and without ratings, and a game whose kickoff time is TBD, **When** the feed is generated, **Then** every response matches the schema.
3. **Given** a feed object with an extra field, a missing required field, or a wrong type, **When** it is checked against the schema, **Then** the check fails.

---

### User Story 3 - Find the schema from the site (Priority: P2)

As a grader or developer browsing the site, I want the schema linked next to the feeds, so I can find it without knowing the URL.

**Independent Test**: The footer's "For developers" column links both feeds and both schemas; the README lists them.

**Acceptance Scenarios**:

1. **Given** any page, **When** I look under "For developers" in the footer, **Then** I see links to the open-spots JSON, the open-spots schema, the neighborhood insights JSON, and the neighborhood insights schema.
2. **Given** the README, **When** I read the developer section, **Then** each feed is listed with its URL and schema.

### Edge Cases

- No open spots: the feed is `{"spots": []}`, which must be valid.
- No weather yet (game too far out): `weather` is `null`.
- Weather marked unavailable: `weather` is an object with `isUnavailable: true` and null summary fields.
- Unrated spot: `averageRating` is `null` and `ratingCount` is 0.
- Kickoff time TBD: `game.isTimeTbd` is true and `start` is still a date-time.
- Older listings without coordinates: `distanceFrom` is the stadium name instead of "Fountain Square"; it is still a string.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The app MUST serve a JSON Schema (draft 2020-12) for the open-spots feed at `/schemas/open-spots.json`.
- **FR-002**: The schema MUST describe every property the feed returns today (top level, spot, game, weather) with its type, nullability, and a description, and MUST disallow properties that aren't documented.
- **FR-003**: The schema MUST document `game.team` as the integers 0, 1 and 2 and explain their meaning.
- **FR-004**: `/open-spots.json` output, its URL, and its field names MUST NOT change.
- **FR-005**: Automated tests MUST check real serialized feed responses (empty, with weather, without weather, rated, unrated, TBD kickoff) against the schema file, and MUST prove the check rejects an extra property, a missing required property, and a wrong type.
- **FR-006**: The footer's "For developers" column MUST link both feeds and both schemas, and the README MUST list them.
- **FR-007**: All pages MUST still pass the W3C checker with no errors, and all existing tests MUST still pass.
- **FR-008**: No new runtime NuGet packages. A test-only schema validator is allowed (revised after code review; see research R2).

### Key Entities

- **Open spots schema**: a static JSON document describing `OpenSpotsFeedResponse` → `PublicSpotProjection[]` → `HomeGame` and `WeatherForecast`, as serialized by ASP.NET Core's default web JSON settings (camelCase names, enums as integers).

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: `/schemas/open-spots.json` returns HTTP 200 with a JSON body on the Azure test site.
- **SC-002**: 100% of the feed variations in FR-005 validate against the schema, and 100% of the three invalid variations are rejected.
- **SC-003**: The existing suite plus the new tests pass with zero failures.
- **SC-004**: Zero W3C errors on the pages after the footer links are added.

## Assumptions

- The feed is serialized by `JsonResult` with ASP.NET Core's default web settings; the project configures no custom JSON options (verified: no `AddJsonOptions` or enum converters).
- "date-time" values use ISO 8601 with an offset, as `DateTimeOffset` serializes.
- Computed properties that `System.Text.Json` serializes today (`game.isCompleted`, `game.displayTeam`, `weather.isAvailable`) are part of the contract and are documented.
