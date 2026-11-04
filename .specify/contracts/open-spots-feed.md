# Open Parking Spots JSON Feed Contract

## Route

`GET /open-spots.json`

The home page links to this public feed. The response is a JSON object with a stable collection property.

## Success response

- **Status**: `200 OK`
- **Content type**: `application/json`
- **Body shape**:

```json
{
  "spots": [
	{
	  "id": "string",
	  "game": {
		"team": "Bengals",
		"date": "2026-09-13T13:00:00-04:00",
		"stadium": "Paycor Stadium"
	  },
	  "address": "public display address",
	  "availableSpaces": 2,
	  "walkingDistance": 0.4,
	  "walkingDistanceUnit": "miles",
	  "pricePerSpot": 25.00,
	  "weather": {
		"summary": "Partly cloudy",
		"temperature": 72,
		"precipitation": "10%"
	  },
	  "rating": {
		"average": 4.5,
		"count": 6
	  }
	}
  ]
}
```

## Contract rules

- Only upcoming listings with at least one available space are returned.
- Results are ordered by ascending walking distance, with a stable secondary order by game date and listing id.
- `rating` may contain `null` for `average` and `0` for `count` when no ratings exist.
- `weather` may be `null` when a forecast is unavailable.
- The feed MUST NOT contain homeowner names, fan names, email addresses, or license plates.
- An empty result is `{"spots":[]}` with status `200 OK`.
