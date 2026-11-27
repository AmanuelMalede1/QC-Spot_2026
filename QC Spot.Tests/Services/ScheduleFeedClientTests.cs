using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Logging.Abstractions;
using QC_Spot.Models;
using QC_Spot.Services;

namespace QC_Spot.Tests.Services;

[TestClass]
public sealed class ScheduleFeedClientTests
{
    [TestMethod]
    public async Task RedsParserSelectsHomeGamesSkipsDuplicatesAndMalformedRecords()
    {
        const string json = "{\"dates\":[{\"games\":[" +
            "{\"gamePk\":\"1\",\"gameDate\":\"2027-04-04T23:10:00Z\",\"venue\":{\"name\":\"Great American Ball Park\"},\"teams\":{\"home\":{\"team\":{\"name\":\"Cincinnati Reds\"}},\"away\":{\"team\":{\"name\":\"Chicago Cubs\"}}}}," +
            "{\"gamePk\":\"2\",\"gameDate\":\"2027-04-05T23:10:00Z\",\"venue\":{\"name\":\"Great American Ball Park\"},\"teams\":{\"home\":{\"team\":{\"name\":\"Chicago Cubs\"}},\"away\":{\"team\":{\"name\":\"Cincinnati Reds\"}}}}," +
            "{\"gamePk\":\"1\",\"gameDate\":\"2027-04-04T23:10:00Z\",\"venue\":{\"name\":\"Great American Ball Park\"},\"teams\":{\"home\":{\"team\":{\"name\":\"Cincinnati Reds\"}},\"away\":{\"team\":{\"name\":\"Chicago Cubs\"}}}}," +
            "{\"gamePk\":\"bad\"}] }]}";
        using var client = new HttpClient(new StubHttpMessageHandler(json));
        var parser = new MlbRedsScheduleClient(client, NullLogger<MlbRedsScheduleClient>.Instance);

        var games = await parser.GetGamesAsync(new DateTimeOffset(2027, 4, 4, 12, 0, 0, TimeSpan.Zero), CancellationToken.None);

        Assert.AreEqual(1, games.Count);
        Assert.AreEqual("Chicago Cubs", games[0].Opponent);
    }

    [TestMethod]
    public async Task RedsParserUsesKnownHomeVenueWhenProviderOmitsVenue()
    {
        const string json = "{\"dates\":[{\"games\":[" +
            "{\"gamePk\":\"missing-venue\",\"gameDate\":\"2027-04-04T23:10:00Z\",\"teams\":{\"home\":{\"team\":{\"name\":\"Cincinnati Reds\"}},\"away\":{\"team\":{\"name\":\"Chicago Cubs\"}}}}]}]}";
        using var client = new HttpClient(new StubHttpMessageHandler(json));
        var parser = new MlbRedsScheduleClient(client, NullLogger<MlbRedsScheduleClient>.Instance);

        var games = await parser.GetGamesAsync(new DateTimeOffset(2027, 4, 4, 12, 0, 0, TimeSpan.Zero), CancellationToken.None);

        Assert.AreEqual(1, games.Count);
        Assert.AreEqual("Great American Ball Park", games[0].Stadium);
    }

    [TestMethod]
    public async Task EspnParserRequiresTwoCompetitorsAndSelectsAwayOpponent()
    {
        const string json = "{\"events\":[" +
            "{\"id\":\"9\",\"date\":\"2027-09-10T23:00:00Z\",\"competitions\":[{\"competitors\":[{\"homeAway\":\"home\",\"team\":{\"displayName\":\"Cincinnati Bengals\"}},{\"homeAway\":\"away\",\"team\":{\"displayName\":\"Cleveland Browns\"}}],\"venue\":{\"fullName\":\"Paycor Stadium\"}}]}," +
            "{\"id\":\"10\",\"competitions\":[{\"competitors\":[]}] }] }";
        using var client = new HttpClient(new StubHttpMessageHandler(json)) { BaseAddress = new Uri("https://example.test") };
        var parser = new EspnScheduleClient(client, ScheduleProviders.Bengals, Team.Bengals, NullLogger<EspnScheduleClient>.Instance);

        var games = await parser.GetGamesAsync(DateTimeOffset.UtcNow, CancellationToken.None);

        Assert.AreEqual(1, games.Count);
        Assert.AreEqual("Cleveland Browns", games[0].Opponent);
    }
}
