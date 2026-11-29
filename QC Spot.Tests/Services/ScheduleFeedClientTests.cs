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
        Assert.IsFalse(games[0].IsTimeTbd, "A game without timeValid is treated as having a real time.");
    }

    [TestMethod]
    public async Task EspnParserMarksGamesWithoutAnnouncedKickoffAsTimeTbd()
    {
        // Shape of the real Jan 10 Browns game: a 05:00 UTC placeholder (midnight ET) and "timeValid": false.
        const string json = "{\"events\":[" +
            "{\"id\":\"401873170\",\"date\":\"2027-01-10T05:00Z\",\"competitions\":[{\"timeValid\":false,\"competitors\":[{\"homeAway\":\"home\",\"team\":{\"displayName\":\"Cincinnati Bengals\"}},{\"homeAway\":\"away\",\"team\":{\"displayName\":\"Cleveland Browns\"}}],\"venue\":{\"fullName\":\"Paycor Stadium\"}}]}," +
            "{\"id\":\"401873156\",\"date\":\"2027-01-01T01:15Z\",\"competitions\":[{\"timeValid\":true,\"competitors\":[{\"homeAway\":\"home\",\"team\":{\"displayName\":\"Cincinnati Bengals\"}},{\"homeAway\":\"away\",\"team\":{\"displayName\":\"Baltimore Ravens\"}}],\"venue\":{\"fullName\":\"Paycor Stadium\"}}]}]}";
        using var client = new HttpClient(new StubHttpMessageHandler(json)) { BaseAddress = new Uri("https://example.test") };
        var parser = new EspnScheduleClient(client, ScheduleProviders.Bengals, Team.Bengals, NullLogger<EspnScheduleClient>.Instance);

        var games = await parser.GetGamesAsync(DateTimeOffset.UtcNow, CancellationToken.None);

        Assert.IsTrue(games.Single(game => game.Opponent == "Cleveland Browns").IsTimeTbd);
        Assert.IsFalse(games.Single(game => game.Opponent == "Baltimore Ravens").IsTimeTbd);
    }

    [TestMethod]
    public async Task RedsParserMarksStartTimeTbdGames()
    {
        const string json = "{\"dates\":[{\"games\":[" +
            "{\"gamePk\":\"7\",\"gameDate\":\"2027-04-04T04:33:00Z\",\"status\":{\"startTimeTBD\":true},\"venue\":{\"name\":\"Great American Ball Park\"},\"teams\":{\"home\":{\"team\":{\"name\":\"Cincinnati Reds\"}},\"away\":{\"team\":{\"name\":\"Chicago Cubs\"}}}}]}]}";
        using var client = new HttpClient(new StubHttpMessageHandler(json));
        var parser = new MlbRedsScheduleClient(client, NullLogger<MlbRedsScheduleClient>.Instance);

        var games = await parser.GetGamesAsync(new DateTimeOffset(2027, 4, 1, 12, 0, 0, TimeSpan.Zero), CancellationToken.None);

        Assert.IsTrue(games.Single().IsTimeTbd);
    }

    [TestMethod]
    public void TbdGameShowsDateAndTimeTbdInsteadOfMidnight()
    {
        var tbd = new HomeGame { Start = new DateTimeOffset(2027, 1, 10, 5, 0, 0, TimeSpan.Zero), IsTimeTbd = true };
        var set = new HomeGame { Start = new DateTimeOffset(2027, 1, 1, 1, 15, 0, TimeSpan.Zero) };

        Assert.AreEqual("Sun, Jan 10 · Time TBD", ScheduleTime.FormatGameStart(tbd));
        Assert.AreEqual("Thu, Dec 31 · 8:15 PM ET", ScheduleTime.FormatGameStart(set));
    }
}
