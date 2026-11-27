# Implementation Plan: Real Cincinnati Home Game Schedules

**Branch**: `Game-Schedules-maledeat` | **Date**: 2026-11-04 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/003-game-schedules/spec.md`

**Note**: This template is filled in by the `/speckit-plan` command; its definition describes the execution workflow.

## Summary

Replace the fixed `SeededHomeGameCatalog` data with a normalized catalog populated by the MLB Reds and ESPN Bengals/FC Cincinnati feeds. Provider adapters will validate and normalize home games into stable, provider-qualified IDs, while a hosted background refresh worker persists successful snapshots to Azure SQL and updates an in-process read model. Refreshes upsert by provider event ID, preserve internal game IDs, and soft-delete by marking games inactive rather than hard-deleting them. Razor Pages will continue using the existing `IHomeGameCatalog` contract and will read persisted snapshots only; no page load will call an external feed.

When a provider fails, its last successful snapshot remains available and healthy providers continue to update independently. Valid empty responses replace only that provider's active snapshot; failed, timed-out, non-2xx, or schema-invalid responses leave the previous snapshot active. The home page will display only active upcoming records, label provider data older than 24 hours as stale, and format each start in Eastern Time.

## Technical Context

<!--
  ACTION REQUIRED: Replace the content in this section with the technical details
  for the project. The structure here is presented in advisory capacity to guide
  the iteration process.
-->

**Language/Version**: C# with .NET 10 and nullable reference types

**Primary Dependencies**: ASP.NET Core Razor Pages, `HttpClientFactory`, Entity Framework Core 10, SQL Server provider, MSTest

**Storage**: Azure SQL through the existing `QcSpotDbContext`; deterministic in-memory/local test path remains supported

**Testing**: MSTest unit, page-handler, integration, and EF Core migration tests with deterministic mocked HTTP responses

**Target Platform**: Azure-hosted ASP.NET Core web application, with local execution in Visual Studio 2026

**Project Type**: Razor Pages web application

**Performance Goals**: Page requests perform zero provider calls and read persisted snapshots; the schedule page responds in under 2 seconds at the 95th percentile under normal load. Each provider request has a 10-second timeout and one retry, and each provider is refreshed at most once every 15 minutes.

**Constraints**: Preserve `IHomeGameCatalog`; retain existing seeded IDs and never hard-delete games; preserve stable `HomeGameId` references; upsert by provider event ID while retaining internal IDs; calculate the Reds window in Eastern Time; distinguish valid empty snapshots from failed snapshots; retain last successful provider snapshots; label results older than 24 hours stale; do not expose provider failures to visitors; use cancellation-aware, structured logging.

**Scale/Scope**: Three external feeds, at most a bounded 60-day Reds window plus provider schedule responses, one normalized snapshot per source event, and the existing home page/parking workflows.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **Code quality**: PASS — provider parsing, normalization, persistence, refresh orchestration, and page consumption have separate responsibilities; existing public catalog interface is retained.
- **Test-first delivery**: PASS — plan includes parser, identity, persistence, refresh failure, page-handler, and integration coverage before implementation completion.
- **Integration/regression coverage**: PASS — tests cover external feed contracts with deterministic fixtures, EF persistence, page rendering, and saved listing resolution.
- **Consistent UX**: PASS — existing Razor Page and shared UI patterns remain; semantic game cards show opponent, Eastern Time, venue, and home/away status, use the specified time format, remain usable at 375px, and label stale data.
- **Performance by design**: PASS — provider calls are moved out of page requests, requests have explicit timeout/retry and refresh limits, refreshes are cancellable, and reads use indexed persisted snapshots with a measurable 95th-percentile target.
- **Platform/dependency constraints**: PASS — implementation targets .NET 10 Razor Pages and existing EF Core/Azure SQL dependencies; no new dependency is required.

## Project Structure

### Documentation (this feature)

```text
specs/003-game-schedules/
├── plan.md              # This file (/speckit-plan command output)
├── research.md          # Phase 0 output (/speckit-plan command)
├── data-model.md        # Phase 1 output (/speckit-plan command)
├── quickstart.md        # Phase 1 output (/speckit-plan command)
├── contracts/           # Phase 1 output (/speckit-plan command)
└── tasks.md             # Phase 2 output (/speckit-tasks command - NOT created by /speckit-plan)
```

### Source Code (repository root)

```text
QC Spot/
├── Data/
│   ├── Migrations/
│   └── QcSpotDbContext.cs
├── Models/
│   └── HomeGame.cs
├── Pages/
│   ├── Index.cshtml
│   └── Index.cshtml.cs
├── Services/
│   ├── IHomeGameCatalog.cs
│   ├── QcSpotMarketplace.cs
│   ├── schedule feed adapters and refresh worker
│   └── SQL/in-memory catalog implementations
└── Program.cs

QC Spot.Tests/
├── Integration/
├── Pages/
└── Services/
    ├── schedule parser tests
    ├── catalog identity and refresh tests
    └── persistence tests
```

**Structure Decision**: Extend the existing single Razor Pages project and its `Services`, `Models`, and `Data` directories. Add feature-focused tests to the existing MSTest project rather than introducing a new application or test project. The implementation must not change the existing `IHomeGameCatalog` signatures.
