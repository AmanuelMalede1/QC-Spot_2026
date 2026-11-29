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

## R2. How to validate the schema in tests

- **Decision (revised after code review, 2026-11-29)**: Use **JsonSchema.Net 9.7.0 in the test project only**, with format validation turned on (`RequireFormatValidation = true`).
- **Rationale**:
  - The first version used a small hand-written checker that understood only the keywords the schema used then. Bradley's review pointed out that it **silently skipped any other keyword**. Adding `maximum`, `pattern`, or `oneOf` later would leave the tests passing while checking nothing, and a test that passes while checking nothing is worse than no test.
  - A full draft 2020-12 implementation closes that gap. The review also showed it was needed: the schema documented ratings as 1 to 5 but enforced only the minimum.
  - This dependency is justified (constitution "Additional Constraints") because it removes a correctness risk. It is test-only and never ships with the app.
- **Alternatives considered**:
  - Keep the hand-written checker and make it throw on unknown keywords. Rejected: it would still re-implement a spec that a maintained library already covers.
  - NJsonSchema. Rejected: it's heavier and centered on code generation.
  - Snapshot comparison of the JSON text. Rejected because it's brittle (values change) and doesn't check types.

## R5. Code review follow-ups (not in this feature)

- **Feed DTO**: serializing `HomeGame` directly exposes internal sync fields (`source`, `sourceGameId`, `isStale`, `isActive`, `lastUpdated`), and any new model field changes the public contract. A feed-specific DTO separates the contract from the model. Tracked as a follow-up issue so this feature keeps its "feed unchanged" requirement.
- **`Link: </schemas/open-spots.json>; rel="describedby"` response header**: makes the feed self-describing (Richardson Maturity Model level 3). Tracked in the same issue.
- **`team` as a string (`"Reds"`)**: clearer, but a breaking change for existing clients. Deferred to a future versioned feed.

## R3. Serialization settings used in tests

- **Decision**: Serialize with `new JsonSerializerOptions(JsonSerializerDefaults.Web)`.
- **Rationale**: `OpenSpotsModel` returns `new JsonResult(response)`, which uses MVC's default options: web defaults, camelCase, and numbers as numbers. The project sets no `AddJsonOptions`, so these settings match the live output in R1.

## R4. Where the schema lives and how it's found

- **Decision**: `wwwroot/schemas/open-spots.json`, served at `/schemas/open-spots.json`. It's linked in the footer's "For developers" column, along with the neighborhood schema (which was not linked before), and listed in the README.
- **Rationale**: Same folder and pattern as the existing schema, and easy for graders and other groups to find.
