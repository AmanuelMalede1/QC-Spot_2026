# Implementation Plan: QC Spot Parking Marketplace

**Branch**: `001-qc-spot-parking` | **Date**: 2026-11-04 | **Spec**: [feature-spec.md](feature-spec.md)

**Input**: Feature specification from `.specify/feature-spec.md`

**Note**: This template is filled in by the `/speckit-plan` command; its definition describes the execution workflow.

## Summary

QC Spot is a Razor Pages marketplace that lets Cincinnati homeowners list in-memory parking
capacity for Bengals, Reds, and FC Cincinnati home games, and lets fans discover, reserve,
and rate those spots. The implementation will use a process-scoped in-memory store,
server-rendered Razor Pages, deterministic seeded game and weather data, shared services for
marketplace rules, and a public JSON projection for open spots.

## Technical Context

<!--
  ACTION REQUIRED: Replace the content in this section with the technical details
  for the project. The structure here is presented in advisory capacity to guide
  the iteration process.
-->

**Language/Version**: C# on .NET 10

**Primary Dependencies**: ASP.NET Core Razor Pages, built-in validation and dependency
injection, existing Bootstrap assets; no new runtime dependency is required for the MVP

**Storage**: Process-scoped in-memory store; data is intentionally lost on process restart

**Testing**: .NET test project with the repository's selected test framework, unit tests for
domain/services, Razor Page handler tests, and integration tests for the JSON feed and key
user flows

**Target Platform**: Local Visual Studio 2026 development and Azure-hosted ASP.NET Core

**Project Type**: Responsive server-rendered web application

**Performance Goals**: Home page and feed responses complete within 3 seconds under the
expected initial workload; reservation capacity updates remain correct under concurrent
attempts; feed ordering is deterministic

**Constraints**: No durable persistence or payment processing in the MVP; public projections
must omit private names, email addresses, and license plates; listing and reservation input
must be validated; missing forecasts must not block browsing or reservations

**Scale/Scope**: Small initial marketplace with one Razor Pages application, one public JSON
feed, three supported Cincinnati sports teams, and in-memory data for one running instance

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

* **Code quality**: PASS — services own domain rules, page models remain focused on request
  orchestration, and the feature is kept within the existing Razor Pages project.
* **Testing**: PASS — automated tests are planned for validation, page handlers, reservation
  capacity, ratings, feed projections, and integration boundaries before implementation is
  complete.
* **UX consistency**: PASS — shared layout, Bootstrap conventions, accessible labels,
  actionable validation/status messages, and responsive phone layouts are included.
* **Performance**: PASS — bounded in-memory reads, deterministic sorting, no blocking
  external calls in request paths, and measurable response goals are defined.
* **Security and observability**: PASS — public DTOs exclude private data, framework-safe
  validation/encoding is required, and structured logs must exclude secrets and personal
  data.
* **Spec-driven workflow**: PASS — tasks map to the approved user stories and acceptance
  scenarios; build and tests are required before completion.

## Project Structure

### Documentation (this feature)

```text
.specify/
├── feature-spec.md      # Approved feature specification
├── plan.md              # This implementation plan
├── research.md          # Phase 0 decisions
├── data-model.md        # Phase 1 entities and rules
├── quickstart.md        # Phase 1 validation guide
├── contracts/           # Phase 1 external contracts
└── tasks.md             # Phase 2 tasks, generated separately
```

### Source Code (repository root)
<!--
  ACTION REQUIRED: Replace the placeholder tree below with the concrete layout
  for this feature. Delete unused options and expand the chosen structure with
  real paths (e.g., apps/admin, packages/something). The delivered plan must
  not include Option labels.
-->

```text
QC Spot/
├── Models/                    # HomeGame, ParkingSpotListing, Reservation, Rating, WeatherForecast
├── Services/                  # in-memory store, game/weather providers, marketplace rules
├── Pages/
│   ├── Index.cshtml(.cs)      # listing form, games, availability, reservation/rating flows
│   ├── OpenSpots.cshtml(.cs)  # public JSON feed page
│   └── Shared/                # existing shared layout and validation partials
└── wwwroot/                   # existing Bootstrap and application styles

QC Spot.Tests/
├── Services/                  # domain, concurrency, and projection tests
├── Pages/                     # Razor Page handler and validation tests
└── Integration/               # feed and end-to-end HTTP boundary tests
```

**Structure Decision**: Extend the existing single Razor Pages project with cohesive domain
models and services, and add a focused test project. Keep the public feed in the same web
application because it is a small documented projection rather than a separate service.

## Complexity Tracking

> **Fill ONLY if Constitution Check has violations that must be justified**

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| None | N/A | The design stays within one web project and one test project, with in-memory storage and no unnecessary abstraction beyond replaceable game/weather providers. |
