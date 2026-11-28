# Metro Biz Advisor Feed Contract

## Request

```http
GET https://metro-biz-advisor-is7024-e5gcbdfqhuaddggw.mexicocentral-01.azurewebsites.net/api/history
Accept: application/json
```

The URL is configurable under `NeighborhoodInsights:BaseUrl`; no API key is required.

## Response

The successful response is a JSON array. Each item is expected to contain:

```json
{
  "id": 12,
  "neighborhood": "Clifton",
  "businessType": "Restaurant",
  "reportedCrimes": 18,
  "buildingPermits": 42,
  "safetyScore": 33.375,
  "growthScore": 71.2,
  "overallScore": 63,
  "savedAtUtc": "2026-11-27T23:12:38.700267"
}
```

The timestamp has no `Z` suffix and MUST be interpreted as UTC.

## Validation and normalization

- The top-level value MUST be an array; any other shape is an unavailable refresh.
- Invalid individual items are skipped rather than invalidating the entire response.
- `neighborhood` and `businessType` MUST be non-empty after trimming.
- Required integer and decimal fields MUST parse successfully.
- `safetyScore`, `growthScore`, and `overallScore` MUST be in the inclusive range 0–100.
- `savedAtUtc` MUST parse as a UTC instant.
- Duplicate neighborhoods use trimmed case-insensitive identity. The newest timestamp wins; equal timestamps use the highest overall score; equal timestamps and equal overall scores keep the first row in feed order.
- The normalized result is sorted by overall score descending, then neighborhood A-Z, and capped at 10 rows.

## Failure classification

| Condition | Classification | Retry |
|---|---|---:|
| 5xx, 408, 429 | transient HTTP failure | once after 2 seconds |
| timeout | timeout | once after 2 seconds |
| network exception | network failure | once after 2 seconds |
| malformed JSON or wrong top-level shape | invalid response | no more than the configured policy allows; no body logged |
| caller cancellation | cancellation | never |
| other HTTP status | HTTP failure | no retry |

Failure logs may contain only provider name, attempt, error category, skipped count, and status code. They MUST NOT contain request URLs, response bodies, or exception messages.
