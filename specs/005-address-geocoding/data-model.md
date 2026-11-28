# Data Model: Address Geocoding

## Parking Spot Listing

Existing entity extended with:

| Field | Type | Required for new listing | Persistence | Notes |
|---|---|---:|---|---|
| `Address` | string | Yes | Existing required column | Original homeowner-entered value; never overwritten by geocoder match. |
| `MatchedAddress` | string? | Yes after successful geocode | Nullable column | Census standardized address shown as confirmation. |
| `Latitude` | double? | Yes after successful geocode | Nullable column | Census `coordinates.y`; nullable for legacy listings. |
| `Longitude` | double? | Yes after successful geocode | Nullable column | Census `coordinates.x`; nullable for legacy listings. |
| `WalkingDistance` | decimal | Yes | Existing column | Straight-line (Haversine) distance in miles to the fixed Fountain Square reference point. Name kept for backward compatibility; it is not a walking route. |

New listings are created only after all three resolved fields are available and the point is within 10 miles. Existing listings remain readable with null location fields.

## Geocode Result

Application result states:

- `Found`: matched address plus valid latitude/longitude.
- `NotFound`: `addressMatches` is empty.
- `OutsideArea`: point is more than 10 miles from Fountain Square.
- `Unavailable`: timeout, non-success HTTP response, malformed JSON, missing fields, or invalid coordinates.

The result carries safe failure metadata only; it must not carry an address into logs.

## Fountain Square Reference Point

A fixed application constant containing the latitude and longitude of Fountain Square, downtown Cincinnati. It is the destination for Haversine distance and the center of the ten-mile service-area rule.

## Relationships and lifecycle

- `ParkingSpotListing.HomeGameId` remains the existing game relationship/identifier.
- Geocoding runs only during a listing POST.
- A failed lookup leaves the submitted form model populated and does not call `TryCreateListing` or persist a row.
- Reservation, rating, team filtering, schedules, weather, and JSON feed projections continue using existing listing fields and behavior.
