using System.Globalization;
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
        var layout = File.ReadAllText(Path.Combine(Root, "Pages", "Shared", "_Layout.cshtml"));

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
        var errors = SchemaChecker.Validate(ReadSchema(), json);
        Assert.AreEqual(0, errors.Count, string.Join(Environment.NewLine, errors));
    }

    private static void AssertInvalid(JsonNode json, string expectedInError)
    {
        var errors = SchemaChecker.Validate(ReadSchema(), json);
        Assert.IsTrue(errors.Any(error => error.Contains(expectedInError, StringComparison.Ordinal)), $"Expected an error mentioning {expectedInError}; got: {string.Join(" | ", errors)}");
    }

    private static string Root => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../QC Spot"));

    private static string ReadSchema() => File.ReadAllText(Path.Combine(Root, "wwwroot", "schemas", "open-spots.json"));

    // A minimal JSON Schema (draft 2020-12) checker for exactly the keywords the QC Spot schemas use, so the tests
    // need no new package (research R2): type, required, properties, additionalProperties: false, items, enum,
    // minimum, and format date-time/uuid.
    private static class SchemaChecker
    {
        public static List<string> Validate(string schemaText, JsonNode instance)
        {
            using var schema = JsonDocument.Parse(schemaText);
            using var value = JsonDocument.Parse(instance.ToJsonString());
            var errors = new List<string>();
            Check(schema.RootElement, value.RootElement, "$", errors);
            return errors;
        }

        private static void Check(JsonElement schema, JsonElement value, string path, List<string> errors)
        {
            if (schema.TryGetProperty("type", out var type) && !MatchesType(type, value))
            {
                errors.Add($"{path}: expected type {type.GetRawText()} but got {value.ValueKind}");
                return;
            }

            if (schema.TryGetProperty("enum", out var allowed) && !allowed.EnumerateArray().Any(option => option.GetRawText() == value.GetRawText()))
            {
                errors.Add($"{path}: {value.GetRawText()} is not one of {allowed.GetRawText()}");
            }

            if (value.ValueKind == JsonValueKind.Number && schema.TryGetProperty("minimum", out var minimum) && value.GetDecimal() < minimum.GetDecimal())
            {
                errors.Add($"{path}: {value.GetRawText()} is below the minimum {minimum.GetRawText()}");
            }

            if (value.ValueKind == JsonValueKind.String && schema.TryGetProperty("format", out var format))
            {
                var text = value.GetString()!;
                var ok = format.GetString() switch
                {
                    "date-time" => text.Contains('T') && DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out _),
                    "uuid" => Guid.TryParseExact(text, "D", out _),
                    _ => true
                };
                if (!ok) errors.Add($"{path}: \"{text}\" is not a valid {format.GetString()}");
            }

            if (value.ValueKind == JsonValueKind.Object)
            {
                var properties = schema.TryGetProperty("properties", out var declared) ? declared : default;
                if (schema.TryGetProperty("required", out var required))
                {
                    foreach (var name in required.EnumerateArray().Select(item => item.GetString()!))
                    {
                        if (!value.TryGetProperty(name, out _)) errors.Add($"{path}: missing required property {name}");
                    }
                }
                foreach (var property in value.EnumerateObject())
                {
                    if (properties.ValueKind == JsonValueKind.Object && properties.TryGetProperty(property.Name, out var propertySchema))
                    {
                        Check(propertySchema, property.Value, $"{path}.{property.Name}", errors);
                    }
                    else if (schema.TryGetProperty("additionalProperties", out var additional) && additional.ValueKind == JsonValueKind.False)
                    {
                        errors.Add($"{path}: property {property.Name} is not allowed");
                    }
                }
            }

            if (value.ValueKind == JsonValueKind.Array && schema.TryGetProperty("items", out var items))
            {
                var index = 0;
                foreach (var item in value.EnumerateArray()) Check(items, item, $"{path}[{index++}]", errors);
            }
        }

        private static bool MatchesType(JsonElement type, JsonElement value)
        {
            var names = type.ValueKind == JsonValueKind.Array ? type.EnumerateArray().Select(name => name.GetString()!) : [type.GetString()!];
            return names.Any(name => name switch
            {
                "object" => value.ValueKind == JsonValueKind.Object,
                "array" => value.ValueKind == JsonValueKind.Array,
                "string" => value.ValueKind == JsonValueKind.String,
                "boolean" => value.ValueKind is JsonValueKind.True or JsonValueKind.False,
                "null" => value.ValueKind == JsonValueKind.Null,
                "number" => value.ValueKind == JsonValueKind.Number,
                "integer" => value.ValueKind == JsonValueKind.Number && value.GetDecimal() % 1 == 0,
                _ => false
            });
        }
    }
}
