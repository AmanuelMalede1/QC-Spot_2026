# Feature Specification: Address Geocoding for Driveway Listings

**Feature Branch**: `Address-Geocoding-bampohka`
**Created**: 2026-11-28
**Status**: Draft
**Input**: User description: "Add address geocoding to QC Spot: when a homeowner lists a driveway, convert the street address to latitude/longitude with the U.S. Census Geocoder so the listing is saved with coordinates (README Requirement 104.0, examples 5.1 and 5.2)."

## Clarifications

### Session 2026-11-28

- Q: How should QC Spot define the “Cincinnati area” for rejecting geocoded addresses? (FR-005) → A: A geocoded address is within the Cincinnati area when it is within 10 miles of downtown Cincinnati, defined as Fountain Square.
- Q: How should QC Spot obtain the latitude and longitude for each game's stadium when calculating the 10-mile Cincinnati-area boundary and listing distance? → A: Use one fixed Fountain Square coordinate for all distance calculations.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Save a listing with coordinates (Priority: P1)

As a homeowner, I want the address I enter for my driveway to be located on the map automatically so that fans can see how far my spot is from downtown Cincinnati (the Fountain Square reference point).

**Why this priority**: This is the core of the feature. Without coordinates, a listing cannot be placed by location or protected by approximate location later (Requirement 105.0).

**Independent Test**: Submit a listing with a known Cincinnati address against a deterministic geocoder response and verify the saved listing holds the returned latitude, longitude, and matched address.

**Acceptance Scenarios**:

1. **Given** I am a homeowner on the QC Spot home page, **When** I submit "412 Elm St, Cincinnati, OH 45220", 2 spaces, $30, and the Bengals game, **Then** the listing is saved with the latitude and longitude returned by the geocoder **And** it appears in the open parking spots list. (QC Spot has no host sign-in or "My Listings" page yet; those belong to a later feature.)
2. **Given** the geocoder returns a match, **When** the listing is saved, **Then** the standardized matched address from the geocoder is stored alongside the address I typed and shown to me as confirmation.
3. **Given** the geocoder returns more than one match, **When** I submit the form, **Then** the system uses the first (best) match returned.

---

### User Story 2 - Reject addresses that cannot be found (Priority: P1)

As a homeowner, I want a clear message when my address cannot be located so that I can correct it instead of publishing a listing fans can't find.

**Why this priority**: Saving a listing without coordinates would break location features and mislead fans (README example 5.2).

**Independent Test**: Simulate a geocoder response with no matches and verify the error message is shown and no listing is saved.

**Acceptance Scenarios**:

1. **Given** the geocoder finds no match for "123 Nowhere Rd", **When** I submit the form, **Then** I see "We couldn't find that address" **And** nothing is saved.
2. **Given** I submit an empty or whitespace-only address, **When** I submit the form, **Then** I see "Enter your street address" **And** the geocoder is not called.
3. **Given** the geocoder returns a match outside the Cincinnati area, **When** I submit the form, **Then** I see "QC Spot only lists driveways in the Cincinnati area" **And** nothing is saved.

---

### User Story 3 - Fail safely when the geocoder is unavailable (Priority: P2)

As a homeowner, I want the form to keep my entries and tell me to try again if the address service is down so that I don't lose my work.

**Why this priority**: The Census Geocoder is an external dependency; outages must not crash the page or save incomplete listings.

**Independent Test**: Simulate a timeout, a non-success HTTP status, and a malformed response, and verify each shows the retry message, keeps the form values, and saves nothing.

**Acceptance Scenarios**:

1. **Given** the geocoder times out or returns an error, **When** I submit the form, **Then** I see "We couldn't check your address right now. Please try again." **And** nothing is saved **And** my other form entries are kept.
2. **Given** the geocoder returns a response that cannot be read, **When** I submit the form, **Then** the system treats it the same as an unavailable service and logs the failure.

---

### Edge Cases

- Address entered in different case or with extra spaces (e.g. "412  elm st cincinnati oh") should still be sent and matched.
- Address without a ZIP code: the request is still sent; if no match, the "couldn't find" message applies.
- Duplicate submissions of the same address by the same host for the same game are not blocked by this feature.
- Existing listings created before this feature have no coordinates; they remain visible and unchanged.
- The geocoder is never called on page load or for fans browsing listings — only when a host submits a listing.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: System MUST send the host's submitted street address to the U.S. Census Geocoder (one-line address lookup) when a listing is submitted.
- **FR-002**: System MUST save the latitude and longitude from the first returned match with the listing.
- **FR-003**: System MUST store the geocoder's matched (standardized) address in addition to the address the host typed, and MUST NOT overwrite the typed address.
- **FR-004**: System MUST show "We couldn't find that address" and MUST NOT save the listing when the geocoder returns no matches.
- **FR-005**: System MUST reject matches more than 10 miles from Fountain Square in downtown Cincinnati with "QC Spot only lists driveways in the Cincinnati area" and MUST NOT save the listing.
- **FR-006**: System MUST reject an address that is empty or contains only whitespace (checked after trimming) with "Enter your street address" and MUST NOT call the geocoder.
- **FR-007**: System MUST apply a 4-second request timeout (configurable) to geocoder calls and MUST show "We couldn't check your address right now. Please try again." on timeout, non-success status, or unreadable response, without saving the listing.
- **FR-008**: System MUST keep the host's other form entries (spaces, price, game) when the address step fails.
- **FR-009**: System MUST log geocoder failures without logging the full street address.
- **FR-010**: The geocoder base URL and timeout MUST be configurable, and the geocoder MUST be replaceable with a test double so tests do not call the live service.
- **FR-011**: Existing listing, reservation, and persistence behavior MUST remain unchanged apart from the new location fields; this feature does not add a new storage system.
- **FR-013**: After a successful listing, the existing post-redirect success message MUST include the geocoder's matched address (for example "Your parking spot is now listed at 412 ELM ST, CINCINNATI, OH, 45220.").
- **FR-014**: The existing `WalkingDistance` field MUST store the straight-line (Haversine) distance in miles from Fountain Square; the field name is kept for backward compatibility.
- **FR-012**: System MUST use one fixed Fountain Square coordinate as the destination for all address-distance calculations, rather than geocoding each stadium separately.

### Key Entities

- **Parking Spot Listing** (existing): gains Latitude, Longitude, and Matched Address. These are filled only after a successful geocode; its calculated distance uses the fixed Fountain Square coordinate.
- **Geocode Result**: the outcome of one lookup — Found (latitude, longitude, matched address), Not Found, Outside Area, or Service Unavailable.
- **Fountain Square Reference Point**: The fixed downtown Cincinnati latitude and longitude used for the 10-mile area check and all listing distance calculations.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 100% of listings created after this feature ships have latitude and longitude; listings created before it may have none and remain readable.
- **SC-002**: A host submitting a valid Cincinnati address gets a saved listing or an error message within 5 seconds.
- **SC-003**: README examples 5.1 and 5.2 pass as automated acceptance tests using a stubbed geocoder.
- **SC-004**: When the geocoder is unavailable, no listing is saved and the page never shows an unhandled error.

## Assumptions

- Addresses are expected to be within 10 miles of Fountain Square in downtown Cincinnati (README Requirement 104.0).
- The U.S. Census Geocoder is free and needs no API key; it is reachable from the deployed Azure App Service.
- Photo upload and price validation (examples 5.3–5.5) are covered by the List My Driveway feature itself, not by this spec.
- Hiding the full address until booking (Requirement 105.0) is a separate feature that will use the coordinates and matched address stored here.
