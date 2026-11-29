# Feature Specification: Multi-Page Site Layout

**Feature Branch**: `Site-Pages-maledeat`

**Created**: 2026-11-28

**Status**: Draft

**Input**: User description: "Make the site look more professional with separate pages. Upcoming home games and 'Have a spot to share' on one page together; available parking and neighborhood insights on another page; Cancel on its own page; Share (the listing form) together with the games; Rate on its own page. Add real information to the Privacy page. Add real images like a professional website would have. Stay in line with constitution.md and the IS 7024 final project requirements."

## Clarifications

### Session 2026-11-28

- Q: "Share" and "Have a spot to share" were both mentioned. Are they the same form, and where does it go? → A: They are the same: the listing form. It sits on the Home page with the upcoming home games.
- Q: Who builds this feature: Claude directly, or prompts run in GitHub Copilot? → A: Claude builds it directly, following every Spec Kit step except the constitution.
- Q: Is feature 006 (neighborhood insights) merged so the Parking page can show it? → A: Yes, it is in master.
- Q: Which course requirements apply? → A: The IS 7024 final project grade sheet (no IS 7021 course exists on the student's Canvas; IS 7024 "Integration with Cloud Systems" is the course this project is built for). Item 10 applies most directly: CSS, images, theme colors for consistent styling, XHTML-strict-style markup, accessible images, and accessibility-friendly color contrast. The feature assignment also requires a feature branch named with the Bearcat ID, all VSDD steps except the constitution, and a pull request reviewed by a teammate before it is merged.
- Q: Where does a homeowner land after listing a spot on the Home page? → A: On the Parking page, with the success message, because the new listing appears in the open spots list there (keeps feature 005 acceptance scenario 1 true).
- Q: What happens to old links such as `/?team=Reds&sort=price-asc` that people may have bookmarked or shared? → A: The Home page redirects them to the Parking page with the same `team` and `sort` values.
- Q: Where do the images come from? → A: Freely licensed photos (Wikimedia Commons or similar) stored in the app's `wwwroot/images` folder, each credited on the Privacy page under "Photo credits". No team logos or trademarked artwork.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Find my way around the site (Priority: P1)

As a fan or homeowner, I want each task on its own page with a clear navigation bar, so that I can find games, parking, cancellation, and ratings without scrolling one long page.

**Why this priority**: Separate pages with consistent navigation are the core of this feature; every other story depends on them.

**Independent Test**: Open each page from the navigation bar and confirm the page title, the highlighted nav item, and that only that page's content and form are shown.

**Acceptance Scenarios**:

1. **Given** any page, **When** I look at the header, **Then** I see the QC Spot logo and links to Home, Find parking, Cancel, Rate, and Privacy, and the link for the current page is marked as current (`aria-current="page"`).
2. **Given** I am on a phone-sized screen, **When** I open the menu button, **Then** the same links are available.
3. **Given** I open the Home page, **Then** I see the upcoming home games and the "Have a spot to share?" listing form, and I do not see the parking list, the cancellation form, or the rating form.
4. **Given** I open `/Parking`, **Then** I see the team filter and sort controls, the available parking spots with reserve forms, and the neighborhood insights table.
5. **Given** I open `/Cancel`, **Then** I see only the cancel-a-reservation form and its instructions.
6. **Given** I open `/Rate`, **Then** I see only the rate-a-spot form and its instructions.
7. **Given** an old link `/?team=Reds&sort=price-asc`, **When** I open it, **Then** I am redirected to `/Parking?team=Reds&sort=price-asc`.

---

### User Story 2 - Complete each task on its own page (Priority: P1)

As a fan or homeowner, I want listing, reserving, canceling, and rating to keep working exactly as before on their new pages.

**Why this priority**: Moving forms must not break any existing behavior or business rule.

**Independent Test**: Submit each form on its new page with valid and invalid input and compare the results to the behavior in features 001–006.

**Acceptance Scenarios**:

1. **Given** valid listing details on the Home page, **When** I submit, **Then** I am redirected to the Parking page, which shows the success message with the matched address and distance, and my spot appears in the open spots list.
2. **Given** invalid listing details, **When** I submit, **Then** the Home page shows the same field errors as before (including the geocoding messages from feature 005).
3. **Given** an open spot on the Parking page, **When** I reserve it with valid details, **Then** the Parking page shows the reservation confirmation ID and keeps my team filter and sort.
4. **Given** a valid confirmation ID and email on the Cancel page, **When** I submit, **Then** the reservation is canceled and the Cancel page shows "Your parking reservation has been canceled."
5. **Given** a wrong email, unknown ID, already-canceled reservation, or a game that has started, **When** I submit on the Cancel page, **Then** I see the same friendly error as before.
6. **Given** a reservation confirmation ID on the Rate page, **When** I submit 1–5 stars, **Then** the rating is saved and the Rate page shows "Thanks for rating this parking spot."; an unknown reservation shows an error.
7. **Given** a reservation was just confirmed, **Then** the confirmation message tells me I can cancel it on the Cancel page or rate it on the Rate page after the game, with links to both.

---

### User Story 3 - Trust the site (Priority: P2)

As a visitor, I want a real privacy page and a polished look with real photos, so that the site feels trustworthy enough to share my name, email, license plate, and address.

**Why this priority**: Trust and presentation matter for a marketplace, and the course grades CSS, images, accessibility, and color contrast.

**Independent Test**: Read the Privacy page; check every image for alt text and every text-on-color pair for contrast.

**Acceptance Scenarios**:

1. **Given** I open the Privacy page, **Then** it explains what QC Spot collects (homeowner name, street address and its looked-up coordinates, spaces, price; fan name, email, license plate; star ratings), why, what is shown publicly (the listing's street address, price, distance, and average rating; never names, emails, or license plates), which outside services are used and what is sent to them (only the listing address is sent to the US Census geocoder; no personal data is sent to the schedule, weather, or Metro Biz Advisor feeds), the cookies the site uses, how long data is kept, and how to ask for data to be removed.
2. **Given** any page, **Then** the header, footer, colors, fonts, and spacing are the same theme on every page.
3. **Given** the Home page, **Then** a hero section shows a real photo of Cincinnati with the headline over it, and the text over the photo meets WCAG AA contrast (at least 4.5:1).
4. **Given** any informative image, **Then** it has meaningful alt text; purely decorative images have empty alt text.
5. **Given** the Privacy page, **Then** a "Photo credits" section names each photo's author, source, and license.

### Edge Cases

- A form posted on its new page fails validation: the same page re-renders with the entered values and errors; other pages are unaffected.
- `/?team=Lakers` or `/?sort=banana`: redirects to `/Parking` with the same values, where the existing fallback (All teams, Closest first) applies.
- `/` with no query string never redirects.
- The listing success message must survive the redirect from Home to Parking (it uses TempData, as today).
- No open spots, no neighborhood snapshot, no upcoming games: each page shows the same empty-state messages as before.
- An image file is missing or slow: the page still renders, the text stays readable (the hero keeps a solid theme color behind the photo).
- JavaScript disabled: navigation and every form still work (the menu toggle only matters on small screens; links remain reachable).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The site MUST have these pages: Home (`/`), Find parking (`/Parking`), Cancel (`/Cancel`), Rate (`/Rate`), and Privacy (`/Privacy`).
- **FR-002**: Home MUST show the upcoming home games (with open-spot counts across all teams, weather, and stale-schedule notices as today) and the "Have a spot to share?" listing form.
- **FR-003**: Parking MUST show the team filter and sort form, the available parking spots with reserve forms, the reservation confirmation, and the neighborhood insights section, with all feature 002, 004, 005, and 006 behavior unchanged.
- **FR-004**: Cancel MUST show only the cancellation form and MUST keep all feature 001 validation and error messages.
- **FR-005**: Rate MUST show only the rating form and MUST keep the existing rating rules and messages.
- **FR-006**: Each page MUST bind and handle only its own form; posting one form MUST NOT validate fields from another.
- **FR-007**: A successful listing MUST redirect to `/Parking` with the existing success message (matched address and distance from Fountain Square).
- **FR-008**: A successful cancellation MUST redirect to `/Cancel` and a successful rating MUST redirect to `/Rate` (Post/Redirect/Get), each showing its existing success message.
- **FR-009**: A GET to `/` that carries a `team` or `sort` query value MUST redirect to `/Parking` with those values unchanged.
- **FR-010**: Every page MUST use the shared layout: a header with the QC Spot logo and the five navigation links, the current link marked with `aria-current="page"`, a skip-to-content link, success and error status messages in one shared style, and a footer with the Privacy link and the open-spots and neighborhood-insights JSON links.
- **FR-011**: The Privacy page MUST contain the content listed in User Story 3, scenario 1, and the photo credits.
- **FR-012**: The site MUST include real, freely licensed photos stored in the application (not hot-linked), at least: a Home hero photo and a photo on each of the Parking, Cancel, and Rate pages. Each image MUST have alt text (or empty alt if decorative), explicit width and height, and lazy loading except the hero.
- **FR-013**: Text and controls MUST meet WCAG 2.1 AA contrast (4.5:1 for normal text, 3:1 for large text) on every theme color used.
- **FR-014**: Markup MUST stay XHTML-style well-formed: lowercase elements and attributes, quoted attribute values, closed void elements (`<img ... />`, `<input ... />`), and correct nesting.
- **FR-015**: The open-spots JSON feed (`/OpenSpots`), the neighborhood insights JSON (`/neighborhood-insights.json`), and their schemas MUST NOT change.
- **FR-016**: No data model, database, or external-service behavior may change.

### Key Entities

No new entities. Existing Listing, Reservation, Rating, HomeGame, and NeighborhoodInsight data are only shown on different pages.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Every page is reachable from every other page in one click.
- **SC-002**: All existing automated tests keep passing after being pointed at the new pages, and every new page handler and redirect has its own tests.
- **SC-003**: Every theme text/background pair used scores at least 4.5:1 on the WebAIM contrast checker (large hero heading at least 3:1).
- **SC-004**: 100% of `<img>` elements have an `alt` attribute, `width`, and `height`.
- **SC-005**: Total image weight on any single page is under 600 KB, so pages stay fast on a phone.
- **SC-006**: Each page renders without server errors when the schedule, weather, and neighborhood feeds are unavailable.

## Assumptions

- The Home page keeps the route `/`; the new routes are `/Parking`, `/Cancel`, and `/Rate`.
- Photos are resized and compressed (about 1600 px wide for the hero, about 900 px for page banners) before being added.
- Privacy text is plain-language student-project wording, not a legal document. Data stays until the team removes it; there is no automatic deletion today, and the page says so.
- Cookies: the app uses only the ASP.NET Core antiforgery cookie and the TempData cookie for one-time status messages; there are no analytics or advertising cookies.
- No sign-in or accounts are added, so "my reservations" remains the confirmation ID the fan saves.
