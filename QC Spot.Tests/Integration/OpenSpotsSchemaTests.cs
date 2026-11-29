using Json.Schema;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using QC_Spot.Models;
using QC_Spot.Pages;
using QC_Spot.Services;

namespace QC_Spot.Tests.Integration;

// Feature 008: wwwroot/schemas/open-spots.json must describe /open-spots.json exactly as the app serializes it,
// so the published schema (IS 7024 grade sheet item 8) can never drift from the real feed.
[TestClass]
public sealed class OpenSpotsSchemaTests
{
    // OpenSpotsModel returns new JsonResult(response); with no custom JSON options that means the web defaults.
    private static readonly JsonSerializerOptions FeedJson = new(JsonSerializerDefaults.Web);

    [TestMethod]
    public void EmptyFeedMatchesTheSchema()
    {
        var catalog = new SeededHomeGameCatalog();
        var marketplace = new QcSpotMarketplace(new InMemoryQcSpotStore(catalog), catalog, NullLogger<QcSpotMarketplace>.Instance);

        AssertValid(Serialize(new OpenSpotsModel(marketplace).OnGet()));
    }

    [TestMethod]
    public void FeedFromTheMarketplaceMatchesTheSchema()
    {
        // Real path: a geocoded listing and an older listing without coordinates, served by the page model.
        var catalog = new SeededHomeGameCatalog();
        var marketplace = new QcSpotMarketplace(new InMemoryQcSpotStore(catalog), catalog, NullLogger<QcSpotMarketplace>.Instance);
        var gameId = catalog.GetGames()[0].Id;
        Assert.IsTrue(marketplace.TryCreateListing("Host", "801 Plum St", 2, 0.41m, gameId, 25m, "801 PLUM ST, CINCINNATI, OH, 45202", 39.10, -84.52, out var error), error);
        Assert.IsTrue(marketplace.TryCreateListing("Older host", "12 Elm St", 1, 1.5m, gameId, 10m, out error), error);

        var json = Serialize(new OpenSpotsModel(marketplace).OnGet());

        Assert.AreEqual(2, json["spots"]!.AsArray().Count);
        AssertValid(json);
    }

    [TestMethod]
    public void EveryFeedVariationMatchesTheSchema()
    {
        var game = new HomeGame { Team = Team.Reds, Opponent = "Chicago Cubs", Start = new DateTimeOffset(2027, 4, 2, 23, 10, 0, TimeSpan.Zero), Stadium = "Great American Ball Park", Source = "mlb-reds", SourceGameId = "777" };
        var tbdGame = new HomeGame { Team = Team.FcCincinnati, Opponent = "Columbus Crew", Start = new DateTimeOffset(2027, 3, 1, 0, 0, 0, TimeSpan.Zero), IsTimeTbd = true, IsStale = true, Stadium = "TQL Stadium" };
        var available = new WeatherForecast { HomeGameId = game.Id, Summary = "Hour 2 · 62°F · 10% chance", Temperature = 62, TemperatureUnit = "F", ShortForecast = "Sunny", Precipitation = "10%", PrecipitationGuidance = "No rain expected", ForecastAsOfUtc = DateTimeOffset.UtcNow };
        var unavailable = new WeatherForecast { HomeGameId = game.Id, IsUnavailable = true };
        var retained = new WeatherForecast { HomeGameId = game.Id, Summary = "Cloudy", Temperature = 50, TemperatureUnit = "F", ForecastAsOfUtc = DateTimeOffset.UtcNow.AddHours(-3), IsRetained = true };

        var response = new OpenSpotsFeedResponse(
        [
            Spot(game, available, averageRating: 4.5, ratingCount: 2),
            Spot(game, unavailable, averageRating: null, ratingCount: 0),
            Spot(game, retained, averageRating: 3, ratingCount: 1),
            Spot(tbdGame, weather: null, averageRating: null, ratingCount: 0, distanceFrom: "TQL Stadium")
        ]);

        AssertValid(JsonSerializer.SerializeToNode(response, FeedJson)!);
    }

    [TestMethod]
    public void SchemaRejectsAnExtraProperty()
    {
        var json = ValidSample();
        json["spots"]![0]!["ownerEmail"] = "leak@example.com";

        AssertInvalid(json, "ownerEmail");
    }

    [TestMethod]
    public void SchemaRejectsAMissingRequiredProperty()
    {
        var json = ValidSample();
        json["spots"]![0]!.AsObject().Remove("address");

        AssertInvalid(json, "address");
    }

    [TestMethod]
    public void SchemaRejectsAWrongType()
    {
        var json = ValidSample();
        json["spots"]![0]!["availableSpaces"] = "two";

        AssertInvalid(json, "availableSpaces");
    }

    [TestMethod]
    public void SchemaRejectsAnUnknownTeamValue()
    {
        var json = ValidSample();
        json["spots"]![0]!["game"]!["team"] = 7;

        AssertInvalid(json, "team");
    }

    [TestMethod]
    public void SchemaRejectsARatingAboveFive()
    {
        // Review (Bradley): the description promises 1 to 5, so the schema must enforce the top end too.
        var json = ValidSample();
        json["spots"]![0]!["averageRating"] = 12;

        AssertInvalid(json, "averageRating");
    }

    [TestMethod]
    public void SchemaRejectsAMalformedDateTime()
    {
        // Proves the validator asserts "format" instead of only annotating it.
        var json = ValidSample();
        json["spots"]![0]!["game"]!["start"] = "next Sunday";

        AssertInvalid(json, "start");
    }

    [TestMethod]
    public void SchemaIsDraft202012AndExplainsTheTeamNumbers()
    {
        using var schema = JsonDocument.Parse(ReadSchema());
        var team = schema.RootElement.GetProperty("properties").GetProperty("spots").GetProperty("items")
            .GetProperty("properties").GetProperty("game").GetProperty("properties").GetProperty("team");

        Assert.AreEqual("https://json-schema.org/draft/2020-12/schema", schema.RootElement.GetProperty("$schema").GetString());
        Assert.IsFalse(string.IsNullOrWhiteSpace(schema.RootElement.GetProperty("title").GetString()));
        CollectionAssert.AreEqual(new[] { 0, 1, 2 }, team.GetProperty("enum").EnumerateArray().Select(value => value.GetInt32()).ToArray());
        var description = team.GetProperty("description").GetString()!;
        foreach (var name in new[] { "Bengals", "Reds", "FC Cincinnati" })
        {
            StringAssert.Contains(description, name);
        }
    }

    [TestMethod]
    public void FooterLinksBothFeedsAndBothSchemasForDevelopers()
    {
        var layout = File.ReadAllText(TestAsset("_Layout.cshtml"));

        StringAssert.Contains(layout, "asp-page=\"/OpenSpots\"");
        StringAssert.Contains(layout, "href=\"/schemas/open-spots.json\"");
        StringAssert.Contains(layout, "href=\"/neighborhood-insights.json\"");
        StringAssert.Contains(layout, "href=\"/schemas/neighborhood-insights.json\"");
    }

    private static PublicSpotProjection Spot(HomeGame game, WeatherForecast? weather, double? averageRating, int ratingCount, string distanceFrom = "Fountain Square") =>
        new(Guid.NewGuid(), "801 Plum St, Cincinnati, OH", 2, 0.41m, "miles", distanceFrom, 25m, game, weather, averageRating, ratingCount);

    private static JsonNode ValidSample() =>
        JsonSerializer.SerializeToNode(new OpenSpotsFeedResponse([Spot(new HomeGame { Opponent = "Baltimore Ravens", Start = DateTimeOffset.UtcNow.AddDays(10) }, null, null, 0)]), FeedJson)!;

    private static JsonNode Serialize(IActionResult result)
    {
        var value = (result as JsonResult)?.Value;
        Assert.IsInstanceOfType<OpenSpotsFeedResponse>(value);
        return JsonSerializer.SerializeToNode(value, FeedJson)!;
    }

    private static void AssertValid(JsonNode json)
    {
        var errors = Validate(json);
        Assert.AreEqual(0, errors.Count, string.Join(Environment.NewLine, errors));
    }

    private static void AssertInvalid(JsonNode json, string expectedInError)
    {
        var errors = Validate(json);
        Assert.IsTrue(errors.Any(error => error.Contains(expectedInError, StringComparison.Ordinal)), $"Expected an error mentioning {expectedInError}; got: {string.Join(" | ", errors)}");
    }

    // Validated with JsonSchema.Net (test project only), which implements all of draft 2020-12, so a keyword added
    // to the schema later is enforced instead of silently skipped (review feedback). Formats such as date-time and
    // uuid are asserted, not just annotated.
    // Parsed once: JsonSchema.Net registers a schema globally by its $id and refuses to register it twice.
    private static readonly Lazy<JsonSchema> Schema = new(() => JsonSchema.FromText(ReadSchema()));

    private static List<string> Validate(JsonNode json)
    {
        using var instance = JsonDocument.Parse(json.ToJsonString());
        var result = Schema.Value.Evaluate(instance.RootElement, new EvaluationOptions { OutputFormat = OutputFormat.List, RequireFormatValidation = true });
        if (result.IsValid) return [];
        return (result.Details ?? [])
            .Where(detail => detail.Errors is { Count: > 0 })
            .SelectMany(detail => detail.Errors!.Select(error => $"{detail.InstanceLocation} [{error.Key}]: {error.Value}"))
            .DefaultIfEmpty("invalid (no details)")
            .ToList();
    }

    // The schema and layout are copied into the test output (see QC Spot.Tests.csproj), so nothing depends on how
    // deep the build output folder is.
    private static string TestAsset(string name) => Path.Combine(AppContext.BaseDirectory, "TestAssets", name);

    private static string ReadSchema() => File.ReadAllText(TestAsset("open-spots.json"));
}
