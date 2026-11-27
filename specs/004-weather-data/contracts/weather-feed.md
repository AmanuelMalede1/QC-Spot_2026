# Weather Feed Contract

## Request

- **Method**: `GET`
- **URI**: `https://api.weather.gov/gridpoints/ILN/35,38/forecast/hourly`
- **Headers**:
  - `User-Agent`: required, configured application name and contact, non-empty
- **Cancellation**: request accepts the hosted-service cancellation token.

## Response shape

```json
{
  "properties": {
	"periods": [
	  {
		"startTime": "2026-11-27T21:00:00-05:00",
		"endTime": "2026-11-27T22:00:00-05:00",
		"temperature": 40,
		"temperatureUnit": "F",
		"probabilityOfPrecipitation": { "value": 31 },
		"shortForecast": "Chance Light Rain"
	  }
	]
  }
}
```

## Normalization rules

1. `properties.periods` must be an array; otherwise the response is invalid.
2. A period is valid only when all required fields parse and `endTime > startTime`.
3. `probabilityOfPrecipitation.value` is required; missing values do not become zero.
4. For a game, select the first valid period where `period.StartUtc <= game.StartUtc < period.EndUtc`.
5. Probability greater than 20 maps to `Bring rain gear for the game`.
6. Probability less than or equal to 20 maps to `No rain expected at game time`.
7. A valid response with zero valid periods is a successful empty snapshot.
8. Invalid JSON, non-success HTTP status, timeout, cancellation, or invalid top-level schema is a failed refresh and must retain the previous successful snapshot.

## Visitor-safe failure behavior

Provider failures are logged as safe structured categories such as `timeout`, `http-status`, `invalid-json`, or `invalid-schema`. The page never renders the provider URL, raw response, exception text, credentials, or stack trace.
