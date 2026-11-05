# QC Spot Test Validation

The test project targets .NET 10 and covers the in-memory marketplace, reservation capacity,
email validation, rating eligibility and averages, and the open-spots JSON projection.

Validation commands from the repository root:

```powershell
dotnet build "QC Spot.slnx"
dotnet test "QC Spot.slnx"
```

The local smoke check starts the Razor Pages app and verifies `/` and `/open-spots.json`.
The current automated suite passes all tests.
