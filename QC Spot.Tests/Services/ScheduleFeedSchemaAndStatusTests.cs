using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using QC_Spot.Models;
using QC_Spot.Services;

namespace QC_Spot.Tests.Services;

[TestClass]
public sealed class ScheduleFeedSchemaAndStatusTests
{
    private static readonly DateTimeOffset Now = new(2027, 4, 4, 12, 0, 0, TimeSpan.Zero);

    private static MlbRedsScheduleClient Reds(string json) =>
        new(new HttpClient(new StubHttpMessageHandler(json)), NullLogger<MlbRedsScheduleClient>.Instance);

    private static EspnScheduleClient Bengals(string json) =>
        new(new HttpClient(new StubHttpMessageHandler(json)) { BaseAddress = new Uri("https://example.test") },
            ScheduleProviders.Bengals, Team.Bengals, NullLogger<EspnScheduleClient>.Instance);

    private static string RedsGame(string pk, string date, string? status = null) =>
        "{\"gamePk\":" + pk + ",\"gameDate\":\"" + date + "\",\"venue\":{\"name\":\"Great American Ball Park\"}," +
        (status is null ? "" : "\"status\":" + status + ",") +
        "\"teams\":{\"home\":{\"team\":{\"name\":\"Cincinnati Reds\"}},\"away\":{\"team\":{\"name\":\"Chicago Cubs\"}}}}";

    private static string BengalsEvent(string id, string? statusName = null) =>
        "{\"id\":\"" + id + "\",\"date\":\"2027-09-10T23:00:00Z\",\"competitions\":[{" +
        (statusName is null ? "" : "\"status\":{\"type\":{\"name\":\"" + statusName + "\"}},") +
        "\"competitors\":[{\"homeAway\":\"home\",\"team\":{\"displayName\":\"Cincinnati Bengals\"}},{\"homeAway\":\"away\",\"team\":{\"displayName\":\"Cleveland Browns\"}}]," +
        "\"venue\":{\"fullName\":\"Paycor Stadium\"}}]}";

    [TestMethod]
    public async Task RedsDateWindowUsesEasternTodayPlusSixtyDays()
    {
        // 02:00 UTC on Apr 5 is still Apr 4 in Eastern Time; the window crosses a month boundary.
        var handler = new StubHttpMessageHandler("{\"dates\":[]}");
        var client = new MlbRedsScheduleClient(new HttpClient(handler), NullLogger<MlbRedsScheduleClient>.Instance);

        await client.GetGamesAsync(new DateTimeOffset(2027, 4, 5, 2, 0, 0, TimeSpan.Zero), CancellationToken.None);

        var query = handler.RequestUri!.Query;
        StringAssert.Contains(query, "teamId=113");
        StringAssert.Contains(query, "startDate=2027-04-04");
        StringAssert.Contains(query, "endDate=2027-06-03");
        StringAssert.Contains(query, "gameType=R");
    }

    [TestMethod]
    public async Task FcCincinnatiParserKeepsHomeMatchesOnly()
    {
        const string json = "{\"events\":[" +
            "{\"id\":\"5\",\"date\":\"2027-05-01T23:30:00Z\",\"competitions\":[{\"competitors\":[{\"homeAway\":\"home\",\"team\":{\"displayName\":\"FC Cincinnati\"}},{\"homeAway\":\"away\",\"team\":{\"displayName\":\"Columbus Crew\"}}],\"venue\":{\"fullName\":\"TQL Stadium\"}}]}," +
            "{\"id\":\"6\",\"date\":\"2027-05-08T23:30:00Z\",\"competitions\":[{\"competitors\":[{\"homeAway\":\"home\",\"team\":{\"displayName\":\"Columbus Crew\"}},{\"homeAway\":\"away\",\"team\":{\"displayName\":\"FC Cincinnati\"}}],\"venue\":{\"fullName\":\"Lower.com Field\"}}]}]}";
        var client = new EspnScheduleClient(new HttpClient(new StubHttpMessageHandler(json)) { BaseAddress = new Uri("https://example.test") },
            ScheduleProviders.FcCincinnati, Team.FcCincinnati, NullLogger<EspnScheduleClient>.Instance);

        var games = await client.GetGamesAsync(Now, CancellationToken.None);

        Assert.AreEqual(1, games.Count);
        Assert.AreEqual("Columbus Crew", games[0].Opponent);
        Assert.AreEqual("TQL Stadium", games[0].Stadium);
        Assert.AreEqual(Team.FcCincinnati, games[0].Team);
    }

    [TestMethod]
    public async Task RedsResponseWithoutDatesArrayIsSchemaInvalid()
    {
        await Assert.ThrowsExactlyAsync<JsonException>(() => Reds("{\"totalGames\":0}").GetGamesAsync(Now, CancellationToken.None));
    }

    [TestMethod]
    public async Task EspnResponseWithoutEventsArrayIsSchemaInvalid()
    {
        await Assert.ThrowsExactlyAsync<JsonException>(() => Bengals("{\"team\":{}}").GetGamesAsync(Now, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<JsonException>(() => Bengals("{\"events\":{}}").GetGamesAsync(Now, CancellationToken.None));
    }

    [TestMethod]
    public async Task ValidEmptyArraysAreAcceptedAsEmptySchedules()
    {
        Assert.AreEqual(0, (await Reds("{\"dates\":[]}").GetGamesAsync(Now, CancellationToken.None)).Count);
        Assert.AreEqual(0, (await Bengals("{\"events\":[]}").GetGamesAsync(Now, CancellationToken.None)).Count);
    }

    [TestMethod]
    public async Task RedsPostponedGameIsReplacedByItsRescheduledEntry()
    {
        var json = "{\"dates\":[" +
            "{\"games\":[" + RedsGame("77", "2027-04-05T23:10:00Z", "{\"codedGameState\":\"D\",\"detailedState\":\"Postponed\"}") + "]}," +
            "{\"games\":[" + RedsGame("77", "2027-04-06T17:10:00Z", "{\"codedGameState\":\"S\",\"detailedState\":\"Scheduled\"}") + "]}]}";

        var games = await Reds(json).GetGamesAsync(Now, CancellationToken.None);

        Assert.AreEqual(1, games.Count);
        Assert.IsFalse(games[0].IsCanceled);
        Assert.AreEqual(new DateTimeOffset(2027, 4, 6, 17, 10, 0, TimeSpan.Zero), games[0].Start);
    }

    [TestMethod]
    public async Task RedsCancelledGameIsFlaggedCanceled()
    {
        var json = "{\"dates\":[{\"games\":[" + RedsGame("78", "2027-04-05T23:10:00Z", "{\"codedGameState\":\"C\",\"detailedState\":\"Cancelled\"}") + "]}]}";

        var games = await Reds(json).GetGamesAsync(Now, CancellationToken.None);

        Assert.AreEqual(1, games.Count);
        Assert.IsTrue(games[0].IsCanceled);
    }

    [TestMethod]
    public async Task EspnCanceledAndPostponedEventsAreFlaggedCanceled()
    {
        var json = "{\"events\":[" + BengalsEvent("1", "STATUS_CANCELED") + "," + BengalsEvent("2", "STATUS_POSTPONED") + "," + BengalsEvent("3", "STATUS_SCHEDULED") + "]}";

        var games = (await Bengals(json).GetGamesAsync(Now, CancellationToken.None)).ToDictionary(game => game.SourceGameId);

        Assert.IsTrue(games["1"].IsCanceled);
        Assert.IsTrue(games["2"].IsCanceled);
        Assert.IsFalse(games["3"].IsCanceled);
    }
}
