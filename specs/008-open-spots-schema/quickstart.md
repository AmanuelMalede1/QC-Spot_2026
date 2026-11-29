# Quickstart: Open Spots JSON Schema

1. Run the tests:

   ```powershell
   dotnet test
   ```

   `OpenSpotsSchemaTests` should pass along with the rest of the suite.
2. After the merge deploys, open the test site:
   - `/schemas/open-spots.json` shows the schema.
   - `/open-spots.json` shows the feed. Compare its fields with the schema.
3. Footer, "For developers": the four links (two feeds, two schemas) open the right files.
4. Optional: paste a feed response and the schema into any draft 2020-12 validator; it should report the response as valid.
