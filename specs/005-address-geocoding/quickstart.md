# Quickstart: Address Geocoding

## Automated validation

1. Register a fake `IAddressGeocoder` that returns a known match for a Cincinnati address and a fixed coordinate.
2. Submit the listing through `IndexModel.OnPostList` with homeowner name, address, spaces, price, and an upcoming game.
3. Assert the listing is saved with the original address, matched address, latitude, longitude, and calculated miles.
4. Return an empty match and assert the exact not-found message, preserved form values, and zero new listings.
5. Return a coordinate beyond ten miles from Fountain Square and assert the area message and zero new listings.
6. Return timeout, non-success, malformed JSON, and invalid-coordinate outcomes and assert the retry message, preserved form values, and zero new listings.
7. Capture geocoder and marketplace logs and assert neither the entered nor matched address appears.
8. Run existing reservation, rating, team-filter, schedule, weather, and JSON-feed tests.

## Manual verification

1. Configure the Census base URL and timeout through local settings or Azure App Service configuration.
2. Start the Razor Pages app.
3. Submit a valid Cincinnati-area driveway listing and confirm the matched address and calculated miles are shown before/with the success result.
4. Submit a deliberately unresolvable address and confirm `We couldn't find that address` appears and no listing is added.
5. Submit an address outside the ten-mile Fountain Square boundary and confirm `QC Spot only lists driveways in the Cincinnati area` appears.
6. Simulate an unavailable endpoint and confirm the retry message appears without an unhandled error or lost form values.
7. Review logs and confirm no homeowner or matched address is present.
8. Run `dotnet build "QC Spot.slnx"` and `dotnet test "QC Spot.slnx"`.
