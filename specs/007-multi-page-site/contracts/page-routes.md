# Contract: Page Routes and Handlers

| Request | Result |
|---------|--------|
| `GET /` | 200, Home (games + listing form) |
| `GET /?team=X` or `/?sort=Y` (either present) | 302 to `/Parking?sort=Y&team=X` (values passed through unchanged) |
| `POST /` (listing form, antiforgery), valid | 302 to `/Parking`, TempData `Success` = "Your parking spot is now listed at {matched} ({miles} miles from Fountain Square)." |
| `POST /`, invalid | 200, Home with field errors |
| `GET /Parking?team=&sort=` | 200, filter/sort form, spots, neighborhood insights |
| `POST /Parking?handler=Reserve`, valid | 200, Parking with the confirmation ID, links to `/Cancel` and `/Rate`, filter and sort kept |
| `POST /Parking?handler=Reserve`, invalid | 200, Parking with an error |
| `GET /Cancel` | 200, cancel form |
| `POST /Cancel`, valid | 302 to `/Cancel`, TempData `Success` = "Your parking reservation has been canceled." |
| `POST /Cancel`, invalid | 200, Cancel with a friendly error |
| `GET /Rate` | 200, rating form |
| `POST /Rate`, valid | 302 to `/Rate`, TempData `Success` = "Thanks for rating this parking spot." |
| `POST /Rate`, invalid | 200, Rate with an error |
| `GET /Privacy` | 200, privacy content + photo credits |
| `GET /OpenSpots`, `GET /neighborhood-insights.json` | Unchanged |

Every page uses the shared `_Layout.cshtml`, which provides:
- a skip link to `#main-content`;
- a nav bar (Home, Find parking, Cancel, Rate, Privacy) with `aria-current="page"` on the current link;
- the `_StatusMessage` partial;
- a footer with the Privacy link and both JSON links.
