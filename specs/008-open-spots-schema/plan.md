# Implementation Plan: Open Spots JSON Schema

**Branch**: `Open-Spots-Schema-maledeat` | **Date**: 2026-11-29 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/008-open-spots-schema/spec.md`

## Summary

Add a static JSON Schema (draft 2020-12) at `wwwroot/schemas/open-spots.json` that documents `/open-spots.json` exactly as it is served today. JsonSchema.Net (test project only) validates real serialized feed responses against it, so the two can't drift apart. The footer's "For developers" column and the README link both feeds and both schemas. No app behavior, feed output, or runtime dependency changes.

## Technical Context

**Language/Version**: C# / .NET 10

**Primary Dependencies**: No new runtime packages. Tests use `System.Text.Json` and JsonSchema.Net 9.7.0 (test project only; added after code review, see research R2).

**Storage**: N/A

**Testing**: MSTest. Serialize `OpenSpotsFeedResponse` with `JsonSerializerDefaults.Web`, the same settings `JsonResult` uses, and validate it against the schema with JsonSchema.Net (format validation on). The schema file is copied into the test output.

**Target Platform**: Azure App Service (static file served by `MapStaticAssets`)

**Project Type**: Web application (Razor Pages)

**Performance Goals**: None. The schema is a static file; the tests run in milliseconds.

**Constraints**: The feed must not change (007 FR-015, 008 FR-004); no new runtime NuGet packages (008 FR-008); W3C-clean markup (007 FR-014).

**Scale/Scope**: 1 schema file, 1 test file, 2 footer links, 1 README section.

## Constitution Check

| Principle | How this plan complies |
|-----------|------------------------|
| I. Code Quality | The schema is a single source of documentation, and the tests use a full draft 2020-12 validator rather than a partial one. |
| II. Test-First Delivery | The tests that check feed variations against the schema, and that it rejects drift, are written first and fail before the schema file exists. |
| III. Integration and Regression Coverage | Feed responses come from the real `QcSpotMarketplace` and in-memory store and are serialized like the app does. A field added to the feed later fails the test. |
| IV. Consistent User Experience | Links go in the existing footer "For developers" column, styled like the current links. |
| V. Performance by Design | No runtime work added. |
| Additional Constraints | No new runtime dependencies (JsonSchema.Net is test-only, justified in research R2); no secrets; framework JSON serialization. |

**Gate**: PASS, with no exceptions.

## Project Structure

### Documentation (this feature)

```text
specs/008-open-spots-schema/
├── spec.md
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/open-spots-feed.md
├── checklists/requirements.md
└── tasks.md
```

### Source Code

```text
QC Spot/
├── wwwroot/schemas/open-spots.json        # NEW: JSON Schema (draft 2020-12)
└── Pages/Shared/_Layout.cshtml            # footer: add the two schema links

QC Spot.Tests/
└── Integration/OpenSpotsSchemaTests.cs    # NEW: feed-vs-schema tests (JsonSchema.Net)

README.md                                  # developer section lists feeds and schemas
```

**Structure Decision**: Keep the schema alongside the existing `wwwroot/schemas/neighborhood-insights.json` so both are served from `/schemas/`.

## Complexity Tracking

None.
