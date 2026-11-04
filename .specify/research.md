# Research: QC Spot Parking Marketplace

## Decision: Use a process-scoped in-memory application store for the initial release

- **Rationale**: The feature specification explicitly requires in-memory storage and the initial workload is modest. A singleton application store can support listings, reservations, games, forecasts, and ratings while keeping the first release simple and locally runnable.
- **Alternatives considered**: A relational database would provide durable Azure storage but exceeds the requested initial scope; browser-only storage would prevent shared availability between homeowners and fans.

## Decision: Seed a deterministic Cincinnati home-game catalog for the initial release

- **Rationale**: The specification requires upcoming Bengals, Reds, and FC Cincinnati home games, but does not name a schedule provider. Seeded game records make local development and acceptance tests repeatable and avoid coupling the MVP to a third-party schedule service.
- **Alternatives considered**: A live sports schedule integration would provide current data but introduces credentials, availability, rate limits, and test nondeterminism. An abstraction can be added later without changing the user-facing contract.

## Decision: Provide weather through a replaceable forecast provider with deterministic initial data

- **Rationale**: Weather is required in the experience, but no provider is specified. An interface-backed provider can return seeded forecast values for the initial catalog and a clear unavailable state when no forecast exists. This supports deterministic tests and future Azure configuration.
- **Alternatives considered**: Calling a live weather API in the first release would add external failure modes and secrets before the core marketplace flow is proven.

## Decision: Use server-rendered Razor Pages and shared application services

- **Rationale**: The repository is an ASP.NET Core Razor Pages application targeting .NET 10. Page models should orchestrate validation and user flow while shared services own marketplace rules, keeping code cohesive and testable.
- **Alternatives considered**: Blazor and MVC would not match the existing project structure or user instruction.

## Decision: Expose the developer feed as a public JSON Razor Page endpoint

- **Rationale**: The feature explicitly asks for a separate page containing a JSON feed. A stable, documented route returning a versioned collection shape is sufficient for the initial consumer contract without adding a separate API project.
- **Alternatives considered**: A separate API service would add deployment and maintenance complexity for a single small feed.

## Decision: Protect public privacy while retaining private reservation verification

- **Rationale**: Listings may contain addresses, names, email addresses, and license plates. Public cards and JSON must omit homeowner names, emails, and license plates; rating submission can use a reservation identifier plus private verification fields.
- **Alternatives considered**: Requiring accounts would improve identity assurance but is outside the feature scope.
