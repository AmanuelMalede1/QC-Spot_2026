# Census Geocoder Contract

## Request

`GET {BaseUrl}/locations/onelineaddress?address={urlEncodedAddress}&benchmark=Public_AR_Current&format=json`

- `BaseUrl` is configuration-driven.
- The address query value is URL encoded.
- The request uses the configured bounded timeout.
- The address-bearing URL is never written to logs.

## Success response

Read:

```text
result.addressMatches[0].matchedAddress
result.addressMatches[0].coordinates.y  # latitude
result.addressMatches[0].coordinates.x  # longitude
```

The first match is authoritative when multiple matches are returned. Coordinates must be finite and within valid latitude/longitude ranges.

## Result mapping

| Condition | Application result | User message | Persist listing |
|---|---|---|---:|
| First match has usable fields and is within 10 miles of Fountain Square | Found | Show matched address and calculated miles | Yes |
| `addressMatches` is empty | NotFound | `We couldn't find that address` | No |
| First match is beyond 10 miles of Fountain Square | OutsideArea | `QC Spot only lists driveways in the Cincinnati area` | No |
| Timeout, non-success status, malformed JSON, missing/invalid fields | Unavailable | `We couldn't check your address right now. Please try again.` | No |
| Empty/whitespace submitted address | Page validation failure | `Enter your street address` | No; do not call service |

## Privacy and observability

Allowed logs contain only safe categories such as timeout, HTTP status, parse failure, or result state. Logs MUST NOT contain the homeowner address, matched address, query URL, or raw response body.
