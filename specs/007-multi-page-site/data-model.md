# Data Model: Multi-Page Site Layout

No entities, columns, migrations, or JSON contracts change (FR-015, FR-016).

## Page models (view state only)

| Page model | Route | Binds | Shows |
|------------|-------|-------|-------|
| `IndexModel` | `/` | `Listing` (`IndexListingInput`) | `UpcomingGames`, `OpenCount(gameId)` across all teams, `WeatherLines(gameId)` |
| `ParkingModel` | `/Parking` | `Reservation` (`ReservationInput`); query `sort`, `team` | `OpenSpots`, `TeamOptions`, `SelectedTeam`, `SortOrder`, `EmptySpotsMessage`, `ConfirmedReservation`, `NeighborhoodInsights` |
| `CancelModel` | `/Cancel` | `Cancellation` (`CancellationInput`) | form + status |
| `RateModel` | `/Rate` | `Rating` (`RatingInput`) | form + status |
| `PrivacyModel` | `/Privacy` | none | static content + photo credits |

## Navigation state

`SiteNavigation.Links` is a static, ordered list of `(Title, Page)` pairs that drives the header, so the five links and their order live in one place. The layout compares each `Page` with the current page path to set `aria-current="page"`.
