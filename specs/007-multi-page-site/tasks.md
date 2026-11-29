# Tasks: Multi-Page Site Layout

**Input**: Design documents from `/specs/007-multi-page-site/`
**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md

**Tests**: Required by the project constitution. Write each test before the implementation it covers and confirm it fails for the expected reason.

## Phase 1: Setup

- [x] T001 Add the five approved photos to `QC Spot/wwwroot/Images/` (resized and compressed; see research R5)
- [x] T002 Add `QC Spot/Pages/SiteNavigation.cs` with the ordered links Home, Find parking, Cancel, Rate, Privacy

## Phase 2: Foundational (shared layout)

- [x] T003 [P] Test: `SiteLayoutTests` asserts that the layout has a skip link to `#main-content`, a logo `<img>` with alt text, nav links built from `SiteNavigation`, `aria-current`, the `_StatusMessage` partial, and footer links to `/Privacy`, `/OpenSpots` and `/neighborhood-insights.json`
- [x] T004 Implement `_Layout.cshtml`, `_Layout.cshtml.css` and `_StatusMessage.cshtml` (FR-010)
- [x] T005 Update `site.css` with theme variables, contrast fixes (research R6), hero, page banner, and card styles (FR-013)

**Checkpoint**: Every existing page renders in the new layout.

## Phase 3: User Story 1 + 2: Separate task pages (P1)

### Tests first

- [x] T006 [P] [US1] `ParkingPageTests`: GET builds the filtered and sorted spots and the neighborhood view; Reserve binds only the Reservation prefix, keeps the sort and filter, sets `ConfirmedReservation`, and shows an error for a missing listing
- [x] T007 [P] [US2] `CancelPageTests`: a valid cancel redirects to `/Cancel` with the success message and restores capacity; wrong email, unknown ID, already canceled and game-started each re-render with a friendly error
- [x] T008 [P] [US2] `RatePageTests`: an unknown reservation shows an error; a valid rating redirects to `/Rate` with the success message
- [x] T009 [P] [US1] `IndexListingTests` and `TeamFilterPageTests`: a successful listing redirects to `/Parking`; GET `/` with `team` or `sort` redirects to `/Parking` with both values unchanged; GET `/` with neither returns the page
- [x] T010 [US1] Re-point the existing sort, filter, availability, reservation, weather and neighborhood tests from `IndexModel` to `ParkingModel` with their assertions unchanged

### Implementation

- [x] T011 [US1] Create `Parking.cshtml.cs`, moving sort, filter, `OpenSpots`, Reserve and neighborhood insights out of `IndexModel`
- [x] T012 [US1] Create `Parking.cshtml` with a page banner photo, the filter/sort search form, spot cards with reserve forms, a confirmation with links to Cancel and Rate, and the insights table
- [x] T013 [US2] Create `Cancel.cshtml(.cs)` with a banner photo and the cancellation form (PRG to `/Cancel`)
- [x] T014 [US2] Create `Rate.cshtml(.cs)` with a banner photo and the rating form (PRG to `/Rate`)
- [x] T015 [US1] Slim down `Index.cshtml(.cs)` to the hero photo, games and listing form with a photo; add the legacy query redirect; redirect a successful listing to `/Parking`; remove `ClearOtherFormState`

**Checkpoint**: All page, handler and integration tests pass, and the quickstart steps 2–7 work.

## Phase 4: User Story 3: Trust (P2)

- [x] T016 [P] [US3] `PrivacyPageTests`: the page covers what is collected, what is public, outside services, cookies, retention, contact, and a photo credit for every image in `wwwroot/Images` except the logo and storyboard
- [x] T017 [US3] Write the Privacy page content and photo credits (FR-011)
- [x] T018 [P] [US3] `MarkupQualityTests`: every `<img>` in `Pages/**/*.cshtml` has `alt`, `width` and `height` and is self-closed; every `<input>` is self-closed; no uppercase tags (FR-012, FR-014)
- [x] T019 [US3] Fix any markup the T018 test reports

## Phase 5: Polish and verification

- [x] T020 Update `ResponsivePageTests` to check the new pages (landmarks, `visually-hidden`, the mobile media query)
- [x] T021 Run `dotnet build` and `dotnet test`; walk through quickstart.md in a browser at desktop and 375 px widths
- [x] T022 Update the README storyboard section to list the new pages
