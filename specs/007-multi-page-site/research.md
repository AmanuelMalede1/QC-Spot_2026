# Research: Multi-Page Site Layout

## R1. How to split one page model into four

- **Decision**: One Razor Page per task, each with its own small page model:
  - `IndexModel`: games plus the listing form.
  - `ParkingModel`: filter and sort, spots, reserve, neighborhood insights.
  - `CancelModel`.
  - `RateModel`.

  The existing input classes (`IndexListingInput`, `ReservationInput`, `CancellationInput`, `RatingInput`) are reused unchanged.
- **Rationale**: Each page binds only its own form (FR-006), so the `ClearOtherFormState` workaround is no longer needed. Page models stay small and follow Razor Pages conventions (constitution I: Code Quality).
- **Alternatives considered**:
  - Keep one `IndexModel` and render a partial view per route. Rejected because the handlers and properties for every form would stay coupled.
  - A shared base page model. Rejected because the pages share almost no state, so a base class would only hide the coupling.

## R2. Where a successful listing lands

- **Decision**: Redirect to `/Parking` with the TempData success message.
- **Rationale**: The homeowner immediately sees the new spot in the open spots list, which is what feature 005 acceptance scenario 1 promises.
- **Alternatives considered**: Stay on Home. Rejected because the new listing would not be visible there.

## R3. Old bookmarked links

- **Decision**: `IndexModel.OnGet` redirects to `/Parking` when the request has a `team` or `sort` query value, passing both through untouched. `ParkingModel` then applies its existing fallback rules.
- **Rationale**: Links shared before this change keep working (FR-009), and validation stays in one place (`ParkingModel`).
- **Alternatives considered**: URL rewrite middleware. Rejected because it adds more moving parts than a two-line check in the handler.

## R4. Shared layout and status messages

- **Decision**: `_Layout.cshtml` gets:
  - a skip link,
  - the logo,
  - five nav links, with `aria-current="page"` set from the current page path,
  - a richer footer.

  A new `_StatusMessage.cshtml` partial renders `TempData["Success"]` once, so every page shows success messages in the same style.
- **Rationale**: Constitution IV requires consistent navigation and status messages, and reuse of shared components.

## R5. Images

- **Decision**:
  - Five freely licensed Wikimedia Commons photos (CC0, CC BY-SA 2.0 and 4.0), downloaded once at 960–1280 px and recompressed to JPEG quality 78.
  - Stored in `wwwroot/Images` and credited on the Privacy page.
  - Every `<img>` has `alt`, `width` and `height`; images other than the hero use `loading="lazy"`.
  - The hero photo sits under a dark navy overlay, so white text keeps at least 4.5:1 contrast even where the photo is bright.
- **Rationale**: IS 7024 item 10 asks for images and accessible images. Constitution V rules out unbounded page weight; the Home page stays at about 520 KB of images.
- **Alternatives considered**:
  - Hot-linking the photos. Rejected because the site would depend on a third party at runtime.
  - Stock-photo sites that require accounts. Rejected because their licensing is harder to cite.

| File | Subject | Author | License | Size |
|------|---------|--------|---------|------|
| hero-skyline.jpg | Cincinnati skyline and Roebling Bridge | w_lemay | CC BY-SA 2.0 | 1280×960, 278 KB |
| share-street.jpg | Elm Street, Over-the-Rhine | Warren LeMay | CC0 | 960×720, 221 KB |
| parking-ballpark.jpg | Great American Ball Park | Davidellias | CC0 | 960×720, 171 KB |
| rate-fans.jpg | Reds game at Great American Ball Park | Bpluke01 | CC BY-SA 4.0 | 960×720, 245 KB |
| cancel-river.jpg | John A. Roebling Suspension Bridge | King of Hearts | CC BY-SA 4.0 | 960×540, 109 KB |

## R6. Theme colors and contrast

Ratios were measured with the WCAG 2.1 relative-luminance formula, the same one the WebAIM checker uses. WCAG AA requires 4.5:1 for normal text.

| Pair | Ratio | Result |
|------|-------|--------|
| Bootstrap secondary `#6c757d` on page `#f7f8fb` (current) | 4.42 | **Fails AA**; replace with `#5a6472` (5.65) |
| Link `#0077cc` on page `#f7f8fb` (current) | 4.38 | **Fails AA**; replace with `#0b5cad` (6.28) |
| White on navy header `#0f2a52` | 14.25 | Pass |
| Gold accent `#f2c14e` on navy `#0f2a52` | 8.49 | Pass (gold is used only on navy) |
| Gold `#f2c14e` on white (found in the walkthrough: Privacy eyebrow) | 1.7 | **Fails AA**; eyebrows on light backgrounds use teal `#1a6670` (6.61) |
| Muted nav text `#c8d3e6` on navy `#0f2a52` | 9.45 | Pass |
| White on teal `#1a6670` | 6.61 | Pass |
| White on hero overlay `#173b72` | 11.02 | Pass |
| Body text `#172033` on `#f7f8fb` | 15.32 | Pass |
| Price `#0c6b5c` on white | 6.42 | Pass |

## R7. Privacy content facts (verified in code)

- **Stored**:
  - Listing: homeowner name, street address, matched address, latitude and longitude, spaces, price, game.
  - Reservation: fan name, email, license plate.
  - Ratings: stars.

  Production data is stored in Azure SQL.
- **Public**: The open-spots page and the `/OpenSpots` JSON show the street address, price, distance, spaces, game, weather and average rating. They never show names, emails or license plates.
- **Sent to outside services**: Only the listing address, which goes to the US Census Geocoder. The schedule (MLB Stats API, ESPN), weather (National Weather Service) and Metro Biz Advisor calls send no personal data.
- **Cookies**: The ASP.NET Core antiforgery cookie and the TempData cookie (one-time messages). No analytics or advertising cookies.
- **Retention**: Nothing is deleted automatically. Data is removed on request through the project's GitHub repository.
