<!--
Sync Impact Report
- Version change: unratified template → 1.0.0
- Modified principles: template placeholders → Code Quality, Test-First Delivery,
  Integration and Regression Coverage, Consistent User Experience, Performance by Design
- Added sections: Additional Constraints, Development Workflow
- Removed sections: none
- Follow-up TODOs: Confirm the original ratification date.
-->

# QC Spot Constitution

## Core Principles

### I. Code Quality

Application code MUST be clear, cohesive, and maintainable. Public APIs, page models,
services, and domain rules MUST use intentional names, explicit responsibilities, and
consistent error handling. Changes MUST address root causes rather than suppressing
warnings or hiding failures. Rationale: consistent, reviewable code reduces defects and
keeps the Razor Pages application safe to evolve.

### II. Test-First Delivery (NON-NEGOTIABLE)

Every behavior change MUST have automated tests that express the expected behavior before
implementation is considered complete. Tests MUST cover the applicable unit, validation,
page-handler, and end-to-end or integration boundaries. A change MUST NOT be accepted when
its relevant tests fail, are skipped without documented justification, or merely assert
implementation details. Rationale: executable specifications make requirements dependable
and prevent regressions.

### III. Integration and Regression Coverage

Changes crossing page models, services, persistence, authentication, or external
boundaries MUST include integration coverage for the affected contract. Defects MUST gain
a regression test before or alongside their fix. Tests MUST use isolated, deterministic
fixtures and MUST not depend on shared mutable state or execution order. Rationale:
integration failures often occur where individually correct components meet.

### IV. Consistent User Experience

Razor Pages MUST provide consistent navigation, layout, terminology, validation feedback,
status messaging, accessibility semantics, and responsive behavior. New pages and changed
flows MUST reuse established shared components and patterns unless a documented usability
reason justifies an exception. User-facing errors MUST be actionable and MUST not expose
sensitive implementation details. Rationale: predictable interaction lowers user error and
makes the product feel coherent.

### V. Performance by Design

Features MUST define relevant performance expectations before implementation and MUST avoid
unbounded work, unnecessary database round trips, synchronous blocking in request paths,
and excessive allocation. Data access MUST select only required data and use appropriate
indexing, pagination, and cancellation where applicable. Performance-sensitive changes MUST
be measured with representative scenarios, and regressions MUST be investigated before
acceptance. Rationale: responsive pages and predictable resource use are core product
quality attributes.

## Additional Constraints

The application MUST target the repository's approved .NET 10 platform and MUST follow
ASP.NET Core Razor Pages conventions. Dependencies MUST be justified, kept current within
compatibility constraints, and minimized. Secrets MUST remain outside source control.
Validation, authorization, output encoding, and data access MUST use framework-supported
safe defaults. Logs MUST be structured, useful for diagnosis, and free of credentials,
tokens, and unnecessary personal data.

## Development Workflow

Specifications MUST define user-visible behavior, acceptance criteria, constraints, and
measurable quality expectations before implementation. Each implementation task MUST map to
the approved specification and MUST remain within scope. Before completion, contributors
MUST run the relevant automated tests and build validation, review the resulting changes,
and record any intentionally deferred risks. Reviews MUST verify compliance with this
constitution, including code quality, test coverage, UX consistency, and performance.

## Governance

This constitution is the governing quality standard for the project. Amendments MUST be
proposed as a documented change, explain their impact, and receive review before adoption.
An amendment that removes or materially redefines a principle requires a MAJOR version
bump; adding or materially expanding a principle or governance section requires a MINOR
version bump; clarifications and wording-only changes require a PATCH bump. The version
MUST be updated whenever the constitution changes, and the amendment date MUST use ISO
format. Every feature review and release readiness review MUST check compliance and record
approved exceptions with an owner, rationale, and expiration or reassessment date.

**Version**: 1.0.0 | **Ratified**: TODO(RATIFICATION_DATE): confirm original adoption date | **Last Amended**: 2026-11-04
