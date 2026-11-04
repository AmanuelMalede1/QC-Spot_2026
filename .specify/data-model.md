# Data Model: QC Spot Parking Marketplace

## HomeGame

Represents a supported Cincinnati home event.

| Field | Rules |
|---|---|
| Id | Required, unique, stable in the running process |
| Team | Required; Bengals, Reds, or FC Cincinnati |
| Start | Required local event date/time |
| Stadium | Required display value |
| IsCompleted | Derived from the current time and event end policy |

Relationships: one HomeGame has zero or more ParkingSpotListings and one game-day WeatherForecast.

## ParkingSpotListing

Represents a homeowner's offering for one HomeGame.

| Field | Rules |
|---|---|
| Id | Required, unique, stable in the running process |
| HomeownerName | Required; private; trim surrounding whitespace |
| Address | Required; private location information used for the listing display |
| TotalSpaces | Required integer greater than zero |
| ReservedSpaces | Derived/count-backed integer from reservations; never greater than TotalSpaces |
| WalkingDistance | Required non-negative numeric distance in a documented unit |
| HomeGameId | Required reference to an upcoming HomeGame |
| PricePerSpot | Required non-negative currency with at most two decimal places |
| AverageRating | Derived from associated ratings; empty until first rating |
| RatingCount | Derived count of accepted ratings |

State transitions: Open while ReservedSpaces is less than TotalSpaces; Full when ReservedSpaces equals TotalSpaces. A full listing is excluded from public availability and the JSON feed.

## Reservation

Represents one fan's claim to one parking space.

| Field | Rules |
|---|---|
| Id | Required, unique confirmation identifier |
| ListingId | Required reference to an open listing |
| FanName | Required; trim surrounding whitespace |
| Email | Required valid email format; private |
| LicensePlate | Required; private; trim surrounding whitespace |
| PriceAtConfirmation | Required snapshot of the displayed listing price |
| CreatedAt | Required timestamp |
| RatingSubmitted | Derived boolean preventing duplicate rating for the reservation |

State transitions: Pending validation → Confirmed when capacity is atomically available; invalid or conflicted attempts are not stored.

## Rating

Represents feedback from a fan after using a reserved spot.

| Field | Rules |
|---|---|
| Id | Required, unique |
| ReservationId | Required, one rating maximum per reservation |
| ListingId | Required reference to the used listing |
| Stars | Required integer from 1 through 5 |
| CreatedAt | Required timestamp after the associated HomeGame is complete |

## WeatherForecast

Represents game-day conditions shown for a HomeGame.

| Field | Rules |
|---|---|
| HomeGameId | Required unique reference to a HomeGame |
| Summary | Optional; unavailable state is valid |
| Temperature | Optional numeric value |
| Precipitation | Optional display value |
| RetrievedAt | Optional timestamp for the forecast data |

## Privacy and public projections

Public pages and the JSON feed expose only the listing address needed to evaluate parking,
capacity, event, walking distance, price, forecast, and rating summary. Homeowner names,
fan names, email addresses, and license plates remain private.
