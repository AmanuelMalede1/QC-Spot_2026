using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using QC_Spot.Services;

namespace QC_Spot.Tests.Services;

[TestClass]
public sealed class NeighborhoodInsightsTests
{
    [TestMethod]
    public void ParseSkipsMalformedRowsAndInterpretsOffsetlessTimestampAsUtc()
    {
        using var document = JsonDocument.Parse("[{\"id\":1,\"neighborhood\":\" Clifton \",\"businessType\":\" Restaurant \",\"reportedCrimes\":2,\"buildingPermits\":3,\"safetyScore\":80,\"growthScore\":70,\"overallScore\":75,\"savedAtUtc\":\"2026-11-27T23:12:38.700267\"},{\"neighborhood\":\"\",\"businessType\":\"Shop\"}]");

        var rows = NeighborhoodInsightsClient.Parse(document.RootElement);

        Assert.AreEqual(1, rows.Count);
        Assert.AreEqual("Clifton", rows[0].Neighborhood);
        Assert.AreEqual(TimeSpan.Zero, rows[0].SavedAtUtc.Offset);
    }

    [TestMethod]
    public void NormalizeDeduplicatesByLatestTimestampThenScoreAndCapsAtTen()
    {
        var saved = DateTimeOffset.UtcNow;
        var feed = Enumerable.Range(0, 12)
            .Select(index => new NeighborhoodInsightFeedItem(index, $"N{index}", "Restaurant", 1, 2, 50, 60, index, saved))
            .Append(new NeighborhoodInsightFeedItem(99, " n1 ", "Shop", 3, 4, 90, 90, 100, saved.AddMinutes(1)))
            .ToArray();

        var rows = NeighborhoodInsightsCatalog.Normalize(feed, saved);

        Assert.AreEqual(10, rows.Count);
        Assert.AreEqual("n1", rows[0].Neighborhood);
        Assert.AreEqual(100, rows[0].OverallScore);
    }
}
