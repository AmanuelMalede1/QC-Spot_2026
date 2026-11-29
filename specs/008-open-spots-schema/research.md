# Research: Open Spots JSON Schema

## R1. What the feed actually returns

- **Decision**: Document the feed exactly as served. The shape was captured from the Azure test site on 2026-11-29:

  ```json
  {"spots":[{"id":"e38716a9-…","address":"801 Plum St, Cincinnati, OH","availableSpaces":2,"walkingDistance":0.41,
    "walkingDistanceUnit":"miles","distanceFrom":"Fountain Square","pricePerSpot":25,
    "game":{"id":"1152558b-…","team":0,"opponent":"Kansas City Chiefs","start":"2026-12-13T21:25:00+00:00",
      "stadium":"Paycor Stadium","isActive":true,"source":"espn-bengals","sourceGameId":"401873119",
      "lastUpdated":"2026-11-29T19:11:58.8197543+00:00","isStale":false,"isTimeTbd":false,
      "isCompleted":false,"displayTeam":"Bengals"},
    "weather":null,"averageRating":null,"ratingCount":0}]}
  ```

- **Rationale**: Other groups may already consume the feed, and 007 FR-015 forbids changing it.
- **Notable findings**:
  - `team` is an integer (0 = Bengals, 1 = Reds, 2 = FC Cincinnati), because the project registers no enum string converter. `displayTeam` carries the readable name.
  - The computed properties `game.isCompleted`, `game.displayTeam` and `weather.isAvailable` are serialized and are part of the contract.
  - `pricePerSpot` and `walkingDistance` are JSON numbers (C# `decimal`).

## R2. How to validate the schema in tests without new dependencies

- **Decision**: Write a small validator in the test project that supports only the keywords the schema uses:
  - `type`, including type arrays such as `["number","null"]`;
  - `required`, `properties`, `additionalProperties: false`, `items`;
  - `enum`, `minimum`;
  - `format` for `date-time` and `uuid`.

  Negative tests prove it rejects drift.
- **Rationale**: Constitution "Additional Constraints" requires dependencies to be justified and minimized. The schema deliberately uses only simple keywords, and the validator is about 60 lines.
- **Alternatives considered**:
  - JsonSchema.Net or NJsonSchema. Rejected because they add a new package for one test file.
  - Snapshot comparison of the JSON text. Rejected because it's brittle (values change) and doesn't check types.

## R3. Serialization settings used in tests

- **Decision**: Serialize with `new JsonSerializerOptions(JsonSerializerDefaults.Web)`.
- **Rationale**: `OpenSpotsModel` returns `new JsonResult(response)`, which uses MVC's default options: web defaults, camelCase, and numbers as numbers. The project sets no `AddJsonOptions`, so these settings match the live output in R1.

## R4. Where the schema lives and how it's found

- **Decision**: `wwwroot/schemas/open-spots.json`, served at `/schemas/open-spots.json`. It's linked in the footer's "For developers" column, along with the neighborhood schema (which was not linked before), and listed in the README.
- **Rationale**: Same folder and pattern as the existing schema, and easy for graders and other groups to find.
