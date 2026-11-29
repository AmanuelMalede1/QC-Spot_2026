# Tasks: Open Spots JSON Schema

**Input**: Design documents from `/specs/008-open-spots-schema/`
**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md

**Tests**: Required by the project constitution. Write the tests first and confirm they fail for the expected reason (the schema file doesn't exist yet).

## Requirement coverage (from /speckit.analyze)

| Requirement | Tasks |
|---|---|
| FR-001 serve the schema at `/schemas/open-spots.json` | T007, T015 |
| FR-002 every property typed and described, no undocumented properties | T002, T004, T005, T007 |
| FR-003 `team` documented as 0/1/2 | T007, T008 |
| FR-004 feed unchanged | T001, T014 |
| FR-005 real responses validated; drift rejected | T003, T004, T005 |
| FR-006 footer links and README | T010, T011, T012 |
| FR-007 W3C clean and existing tests pass | T013, T014 |
| FR-008 no new runtime packages | T002, T016 (test-only validator) |
| SC-001 to SC-004 | T015, T003–T005, T013, T014 |

Analysis result: no gaps, conflicts, or ambiguous requirements. Constitution check: PASS (test-first ordering in Phase 2; the only new package is test-only and justified in research R2).

## Phase 1: Setup

- [x] T001 Confirm the live feed shape on the Azure test site and record it in research.md (R1)

## Phase 2: User Story 2: Keep the schema honest (P1), tests first

- [x] T002 [US2] Create `QC Spot.Tests/Integration/OpenSpotsSchemaTests.cs` with a minimal draft 2020-12 checker. Supported keywords: `type` (single or array), `required`, `properties`, `additionalProperties: false`, `items`, `enum`, `minimum`, and `format` for `date-time` and `uuid`.
- [x] T003 [P] [US2] Test that an empty feed matches the schema
- [x] T004 [P] [US2] Test feed variations against the schema: weather available, weather unavailable, weather null, rated, unrated, TBD kickoff, and an older listing without coordinates
- [x] T005 [P] [US2] Test that the checker rejects an extra property, a missing required property, and a wrong type
- [x] T006 [US2] Run the tests and confirm they fail because `wwwroot/schemas/open-spots.json` doesn't exist

## Phase 3: User Story 1: Publish the schema (P1)

- [x] T007 [US1] Create `QC Spot/wwwroot/schemas/open-spots.json`: draft 2020-12, with a title, description, a description on every property, the `team` enum 0/1/2 with its meaning, and `additionalProperties: false` everywhere
- [x] T008 [US1] Test that the schema declares draft 2020-12 and documents the `team` values
- [x] T009 [US1] Run the tests; all schema tests now pass

## Phase 4: User Story 3: Make it findable (P2)

- [x] T010 [P] [US3] Test that the footer links `/open-spots.json`, `/schemas/open-spots.json`, `/neighborhood-insights.json`, and `/schemas/neighborhood-insights.json`
- [x] T011 [US3] Add the two schema links to the footer's "For developers" column in `_Layout.cshtml`
- [x] T012 [P] [US3] Add a "Developer feeds" section to README.md listing both feeds and both schemas

## Phase 5: Polish and verification

- [x] T013 Run the full suite; zero failures
- [x] T014 Check that `/open-spots.json` output is unchanged (FR-004) and run the W3C checker on a page with the new footer (FR-007)
- [ ] T015 After deploy, confirm on the Azure test site that `/schemas/open-spots.json` returns 200 (SC-001)

## Phase 6: Code review fixes (Bradley, 2026-11-29)

- [x] T016 [US2] Replace the in-test checker with JsonSchema.Net (test project only) with format validation on; parse the schema once (it is registered globally by `$id`)
- [x] T017 [US2] Test that a rating above 5 is rejected; confirm it fails, then add `"maximum": 5` to `averageRating`
- [x] T018 [P] [US2] Test that a malformed date-time is rejected (proves formats are asserted)
- [x] T019 [US2] Copy the schema and layout into the test output (`TestAssets/`) and load them from `AppContext.BaseDirectory` instead of `../../../../`
- [x] T020 Record the deferred review items (feed DTO, `Link: rel="describedby"` header, `team` as a string) in research R5 and a follow-up issue
