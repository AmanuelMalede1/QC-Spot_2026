# Contract: Open Spots Feed and Schema

| Request | Result |
|---------|--------|
| `GET /open-spots.json` | 200 `application/json`. Unchanged: `{ "spots": [ … ] }`, camelCase, `team` as an integer |
| `GET /schemas/open-spots.json` | 200 `application/json`. JSON Schema draft 2020-12 describing the response above |
| `GET /schemas/neighborhood-insights.json` | 200. Unchanged |

Rules:
- The schema is strict: every property is required and `additionalProperties` is `false`.
- Adding, renaming, or removing a feed field is a contract change. It requires updating the schema in the same change, and the schema tests enforce this.
- Footer "For developers" links: Open spots JSON, Open spots schema, Neighborhood insights JSON, Neighborhood insights schema.
