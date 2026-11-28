# Neighborhood Insights JSON Contract

## Endpoint

```http
GET /neighborhood-insights.json
Accept: application/json
```

The endpoint reads the current in-memory catalog only. It MUST NOT call Metro Biz Advisor, the database, or trigger a refresh during the request.

## Response envelope

```json
{
  "updatedAt": "2026-11-27T18:12:38-05:00",
  "isStale": false,
  "items": [
	{
	  "neighborhood": "Clifton",
	  "businessType": "Restaurant",
		"reportedCrimes": 18,
	  "buildingPermits": 42,
	  "safetyScore": 33.4,
	  "growthScore": 71.2,
	  "overallScore": 63.0,
	  "savedAt": "Nov 27, 6:12 PM ET"
	}
  ]
}
```

When no snapshot has ever loaded:

```json
{
  "updatedAt": null,
  "isStale": false,
  "items": []
}
```

When a valid empty snapshot has loaded, the response is:

```json
{
  "updatedAt": "2026-11-27T23:12:38.700267Z",
  "isStale": false,
  "items": []
}
```

`updatedAt` is the snapshot update instant in ISO 8601 format. `isStale` is false for current and valid-empty snapshots, true only when displayed rows are retained after a failed refresh, and false with `updatedAt: null` when no snapshot exists. A valid empty snapshot maps to `No neighborhood insights are available yet.` in the HTML page; no snapshot maps to `Neighborhood insights are unavailable right now.` The `items` array uses the same ordering and maximum of 10 rows as the home page. JSON scores are numeric and constrained to 0–100; the HTML page formats safety to one decimal place.

The associated HTML section uses a heading and table caption, `<th scope="col">` header cells, and `role="status"` for empty, unavailable, and stale messages.

The checked-in schema at `wwwroot/schemas/neighborhood-insights.json` requires `updatedAt`, `isStale`, and `items`, disallows additional response properties, requires every item field, disallows additional item properties, and constrains all score fields to 0–100 inclusive.

## Privacy and stability

The response does not expose homeowner names, raw provider responses, request URLs, or provider diagnostics. Field names and envelope shape are documented by `wwwroot/schemas/neighborhood-insights.json`.
