# Research: Address Geocoding

## Decision: Typed replaceable geocoder boundary

- **Decision**: Define a focused `IAddressGeocoder` contract with a concrete U.S. Census adapter using the existing `HttpClientFactory`; inject a deterministic fake in tests.
- **Rationale**: Keeps external HTTP, JSON parsing, timeout handling, and page workflow testable without live network calls. It adds no package.
- **Alternatives considered**: Calling `HttpClient` directly from `IndexModel` was rejected because it couples page handling to transport details and complicates failure testing.

## Decision: Census response parsing

- **Decision**: Request the configured one-line endpoint with URL-encoded address, `benchmark=Public_AR_Current`, and `format=json`. Read only `result.addressMatches[0]`, `matchedAddress`, `coordinates.y` latitude, and `coordinates.x` longitude.
- **Rationale**: Matches the supplied feed contract and avoids depending on unrelated response fields.
- **Alternatives considered**: Treating the first response object as sufficient without validating fields was rejected because malformed coordinates could create invalid listings.

## Decision: Distance and service-area policy

- **Decision**: Use a fixed Fountain Square reference coordinate and Haversine distance in miles. Accept a result at or within 10 miles; reject points beyond 10 miles.
- **Rationale**: Deterministic, network-independent, and directly aligned with the clarification for FR-005. The same calculation supplies the stored listing distance.
- **Alternatives considered**: Geocoding every stadium was rejected because the specification selected one fixed Fountain Square destination and it would add external requests.

## Decision: Persistence compatibility

- **Decision**: Add nullable latitude/longitude and matched-address fields to the existing listing entity and EF mapping, then generate an additive migration. Existing rows remain valid with null location fields.
- **Rationale**: Preserves existing Azure SQL data and the in-memory store contract while enabling new listings to require successful geocoding before creation.
- **Alternatives considered**: A separate location table was rejected as unnecessary scope and an extra relationship for a small value object.

## Decision: Failure and privacy handling

- **Decision**: Distinguish not found, outside area, and unavailable/malformed responses. Use exact user-facing messages from the specification. Log only status/error category and safe identifiers; never log the submitted address, matched address, or address-bearing URL.
- **Rationale**: Gives homeowners actionable feedback while satisfying the privacy requirement and preserving form values on failed POSTs.
- **Alternatives considered**: Logging the request URL for diagnostics was rejected because it contains the homeowner address.

## Decision: Timeout and configuration

- **Decision**: Configure the geocoder base URL and timeout through application configuration and set the `HttpClient` timeout from those options. Use one bounded request per listing submission.
- **Rationale**: Supports Azure deployment configuration, prevents hung submissions, and meets the five-second target without adding dependencies.
- **Alternatives considered**: An unbounded default client timeout was rejected because external dependency failure must fail safely.
