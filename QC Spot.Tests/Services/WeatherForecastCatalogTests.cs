using System.Net;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using QC_Spot.Data;
using QC_Spot.Models;
using QC_Spot.Pages;
using QC_Spot.Services;

namespace QC_Spot.Tests.Services;

[TestClass]
public sealed class WeatherForecastCatalogTests
{
    [TestMethod]
    public async Task MatchingGameGetsForecastAndGameBeyondHorizonGetsCloserMessage()
    {
        var hour = WeatherTestData.NextDayHour();
        var games = await WeatherTestData.GamesAsync(("near", hour.AddHours(3).AddMinutes(10)), ("far", hour.AddDays(20)));
        var handler = new ScriptedWeatherHandler(WeatherTestData.Json(WeatherTestData.Day(hour, precipitation: 40)));
        var weather = new WeatherForecastCatalog(games, WeatherTestData.Client(handler));

        await weather.RefreshAsync(CancellationToken.None);

        var near = weather.GetForecast(WeatherTestData.GameId("near"));
        Assert.IsNotNull(near);
        Assert.AreEqual(63, near.Temperature);
        Assert.AreEqual("Hour 3", near.ShortForecast);
        Assert.AreEqual(WeatherProvider.RainGearMessage, near.PrecipitationGuidance);
        Assert.IsFalse(near.IsRetained);
        CollectionAssert.AreEqual(new[] { WeatherProvider.ForecastCloserMessage }, WeatherDisplay.Lines(weather.GetForecast(WeatherTestData.GameId("far"))).ToArray());
    }

    [TestMethod]
    public async Task GameLoadedAfterRefreshGetsForecastWithoutAnotherRequest()
    {
        var hour = WeatherTestData.NextDayHour();
        var games = new ScheduleHomeGameCatalog(new SeededHomeGameCatalog(), Array.Empty<IScheduleProviderClient>());
        var handler = new ScriptedWeatherHandler(WeatherTestData.Json(WeatherTestData.Day(hour)));
        var weather = new WeatherForecastCatalog(games, WeatherTestData.Client(handler));

        await weather.RefreshAsync(CancellationToken.None); // runs before any games are loaded
        await games.ApplySuccessfulSnapshotAsync(ScheduleProviders.Reds, new[] { ScheduleTestData.Game(id: "late", start: hour.AddHours(5)) }, DateTimeOffset.UtcNow, CancellationToken.None);

        Assert.AreEqual("Hour 5", weather.GetForecast(WeatherTestData.GameId("late"))!.ShortForecast);
        Assert.AreEqual(1, handler.Calls);
    }

    [TestMethod]
    public async Task RescheduledGameIsRematchedToItsNewHour()
    {
        var hour = WeatherTestData.NextDayHour();
        var games = await WeatherTestData.GamesAsync(("moved", hour.AddHours(2)));
        var weather = new WeatherForecastCatalog(games, WeatherTestData.Client(new ScriptedWeatherHandler(WeatherTestData.Json(WeatherTestData.Day(hour)))));
        await weather.RefreshAsync(CancellationToken.None);

        await games.ApplySuccessfulSnapshotAsync(ScheduleProviders.Reds, new[] { ScheduleTestData.Game(id: "moved", start: hour.AddHours(7)) }, DateTimeOffset.UtcNow.AddMinutes(16), CancellationToken.None);

        Assert.AreEqual("Hour 7", weather.GetForecast(WeatherTestData.GameId("moved"))!.ShortForecast);
    }

    [TestMethod]
    public async Task FailedRefreshKeepsLastForecastWithAsOfLabel()
    {
        var hour = WeatherTestData.NextDayHour();
        var games = await WeatherTestData.GamesAsync(("g", hour.AddHours(1)));
        var clock = new FixedTimeProvider(DateTimeOffset.UtcNow);
        var handler = new ScriptedWeatherHandler(WeatherTestData.Json(WeatherTestData.Day(hour)), WeatherTestData.Status(HttpStatusCode.ServiceUnavailable));
        var weather = new WeatherForecastCatalog(games, WeatherTestData.Client(handler), timeProvider: clock);
        await weather.RefreshAsync(CancellationToken.None);

        clock.Current = clock.Current.AddMinutes(61);
        await weather.RefreshAsync(CancellationToken.None);

        var forecast = weather.GetForecast(WeatherTestData.GameId("g"))!;
        Assert.IsTrue(forecast.IsRetained);
        Assert.AreEqual("Hour 1", forecast.ShortForecast);
        StringAssert.StartsWith(WeatherDisplay.Lines(forecast).Last(), "Forecast as of ");
        Assert.AreEqual(3, handler.Calls); // 1 success + failed attempt + one retry
    }

    [TestMethod]
    public async Task ForecastOlderThanTwelveHoursIsUnavailable()
    {
        var hour = WeatherTestData.NextDayHour();
        var games = await WeatherTestData.GamesAsync(("g", hour.AddHours(20)));
        var clock = new FixedTimeProvider(DateTimeOffset.UtcNow);
        var weather = new WeatherForecastCatalog(games, WeatherTestData.Client(new ScriptedWeatherHandler(WeatherTestData.Json(WeatherTestData.Day(hour)))), timeProvider: clock);
        await weather.RefreshAsync(CancellationToken.None);

        clock.Current = clock.Current.AddHours(12);
        Assert.IsFalse(weather.GetForecast(WeatherTestData.GameId("g"))!.IsUnavailable);

        clock.Current = clock.Current.AddMinutes(1);
        CollectionAssert.AreEqual(new[] { WeatherProvider.ForecastUnavailableMessage }, WeatherDisplay.Lines(weather.GetForecast(WeatherTestData.GameId("g"))).ToArray());
    }

    [TestMethod]
    public async Task RefreshMakesAtMostOneRequestPerInterval()
    {
        var hour = WeatherTestData.NextDayHour();
        var clock = new FixedTimeProvider(DateTimeOffset.UtcNow);
        var handler = new ScriptedWeatherHandler(WeatherTestData.Json(WeatherTestData.Day(hour)));
        var weather = new WeatherForecastCatalog(await WeatherTestData.GamesAsync(), WeatherTestData.Client(handler), timeProvider: clock);

        await weather.RefreshAsync(CancellationToken.None);
        clock.Current = clock.Current.AddMinutes(30);
        await weather.RefreshAsync(CancellationToken.None);
        clock.Current = clock.Current.AddMinutes(28); // 58 minutes after the fetch
        await weather.RefreshAsync(CancellationToken.None);
        Assert.AreEqual(1, handler.Calls);
    }

    [TestMethod]
    public async Task TimerTickSlightlyUnderTheIntervalStillRefreshes()
    {
        // The worker's timer starts before the first fetch records its time, so the next tick
        // arrives a few seconds short of 60 minutes after it. It must refresh, not wait a second hour.
        var hour = WeatherTestData.NextDayHour();
        var timerStart = DateTimeOffset.UtcNow;
        var clock = new FixedTimeProvider(timerStart.AddSeconds(5));
        var handler = new ScriptedWeatherHandler(WeatherTestData.Json(WeatherTestData.Day(hour)));
        var weather = new WeatherForecastCatalog(await WeatherTestData.GamesAsync(), WeatherTestData.Client(handler), timeProvider: clock);
        await weather.RefreshAsync(CancellationToken.None);

        clock.Current = timerStart.AddMinutes(60); // next timer tick: 59m55s after the fetch
        await weather.RefreshAsync(CancellationToken.None);

        Assert.AreEqual(2, handler.Calls);
    }

    [TestMethod]
    public async Task RefreshIntervalComesFromConfiguredRefreshMinutes()
    {
        var hour = WeatherTestData.NextDayHour();
        var clock = new FixedTimeProvider(DateTimeOffset.UtcNow);
        var handler = new ScriptedWeatherHandler(WeatherTestData.Json(WeatherTestData.Day(hour)));
        var settings = WeatherTestData.Options();
        settings.RefreshMinutes = 30;
        var weather = new WeatherForecastCatalog(await WeatherTestData.GamesAsync(), WeatherTestData.Client(handler, settings),
            timeProvider: clock, options: Microsoft.Extensions.Options.Options.Create(settings));

        await weather.RefreshAsync(CancellationToken.None);
        clock.Current = clock.Current.AddMinutes(28);
        await weather.RefreshAsync(CancellationToken.None);
        Assert.AreEqual(1, handler.Calls);

        clock.Current = clock.Current.AddMinutes(2);
        await weather.RefreshAsync(CancellationToken.None);
        Assert.AreEqual(2, handler.Calls);
    }

    [TestMethod]
    public async Task DatabaseFailureNeverHidesAFreshForecast()
    {
        var hour = WeatherTestData.NextDayHour();
        var games = await WeatherTestData.GamesAsync(("g", hour.AddHours(2)));
        var database = new FailingDbContextFactory();
        var weather = new WeatherForecastCatalog(games, WeatherTestData.Client(new ScriptedWeatherHandler(WeatherTestData.Json(WeatherTestData.Day(hour)))), database);

        await weather.RefreshAsync(CancellationToken.None); // load and save both fail

        var forecast = weather.GetForecast(WeatherTestData.GameId("g"))!;
        Assert.AreEqual("Hour 2", forecast.ShortForecast);
        Assert.IsFalse(forecast.IsRetained);
        Assert.IsTrue(database.Attempts >= 2);
    }

    [TestMethod]
    public async Task PageReadsNeverTouchTheDatabase()
    {
        var hour = WeatherTestData.NextDayHour();
        var games = await WeatherTestData.GamesAsync(("g", hour.AddHours(2)));
        var database = new FailingDbContextFactory();
        var weather = new WeatherForecastCatalog(games, WeatherTestData.Client(new ScriptedWeatherHandler(WeatherTestData.Json(WeatherTestData.Day(hour)))), database);

        Assert.IsNull(weather.GetForecast(WeatherTestData.GameId("g")));
        Assert.AreEqual(0, database.Attempts);
    }

    [TestMethod]
    public async Task InactiveGameShowsNoForecast()
    {
        var hour = WeatherTestData.NextDayHour();
        var games = await WeatherTestData.GamesAsync(("gone", hour.AddHours(1)));
        var weather = new WeatherForecastCatalog(games, WeatherTestData.Client(new ScriptedWeatherHandler(WeatherTestData.Json(WeatherTestData.Day(hour)))));
        await weather.RefreshAsync(CancellationToken.None);

        await games.ApplySuccessfulSnapshotAsync(ScheduleProviders.Reds, Array.Empty<ExternalGame>(), DateTimeOffset.UtcNow.AddMinutes(16), CancellationToken.None);

        Assert.IsNull(weather.GetForecast(WeatherTestData.GameId("gone")));
    }

    [TestMethod]
    public async Task SavedForecastSurvivesRestartAndFailureIsRecorded()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<QcSpotDbContext>().UseSqlite(connection).Options;
        await using (var setup = new QcSpotDbContext(options)) setup.Database.EnsureCreated();
        var factory = new TestDbContextFactory(options);
        var hour = WeatherTestData.NextDayHour();
        var games = await WeatherTestData.GamesAsync(("g", hour.AddHours(4)));

        var first = new WeatherForecastCatalog(games, WeatherTestData.Client(new ScriptedWeatherHandler(WeatherTestData.Json(WeatherTestData.Day(hour)))), factory);
        await first.RefreshAsync(CancellationToken.None);

        // After a restart weather.gov is down: the saved forecast is shown as retained.
        var restarted = new WeatherForecastCatalog(games, WeatherTestData.Client(new ScriptedWeatherHandler(WeatherTestData.Status(HttpStatusCode.BadGateway))), factory);
        await restarted.RefreshAsync(CancellationToken.None);

        var forecast = restarted.GetForecast(WeatherTestData.GameId("g"))!;
        Assert.AreEqual("Hour 4", forecast.ShortForecast);
        Assert.IsTrue(forecast.IsRetained);
        await using var db = new QcSpotDbContext(options);
        var state = db.WeatherRefreshStates.Single();
        Assert.AreEqual("provider-failure", state.LastErrorCategory);
        Assert.IsNotNull(state.LastSuccessfulUtc);
    }

    [TestMethod]
    public async Task PageRequestsNeverCallWeatherGov()
    {
        var hour = WeatherTestData.NextDayHour();
        var games = await WeatherTestData.GamesAsync(("g", hour.AddHours(1)));
        var handler = new ScriptedWeatherHandler(WeatherTestData.Json(WeatherTestData.Day(hour)));
        var weather = new WeatherForecastCatalog(games, WeatherTestData.Client(handler));
        var store = new InMemoryQcSpotStore(games);
        var marketplace = new QcSpotMarketplace(store, games, NullLogger<QcSpotMarketplace>.Instance, weather);
        marketplace.TryCreateListing("Pat", "1 Main St", 2, 0.5m, WeatherTestData.GameId("g"), 20m, out _);
        var model = new IndexModel(marketplace, new FakeAddressGeocoder());
        var parking = new ParkingModel(marketplace);

        model.OnGet();
        parking.OnGet();
        _ = model.WeatherLines(WeatherTestData.GameId("g"));
        _ = parking.OpenSpots.Select(spot => spot.Weather).ToList();

        Assert.AreEqual(0, handler.Calls);
        CollectionAssert.AreEqual(new[] { WeatherProvider.ForecastCloserMessage }, model.WeatherLines(WeatherTestData.GameId("g")).ToArray());
    }

    [TestMethod]
    public async Task GameCardAndParkingCardShowTheSameForecast()
    {
        var hour = WeatherTestData.NextDayHour();
        var games = await WeatherTestData.GamesAsync(("g", hour.AddHours(2)));
        var weather = new WeatherForecastCatalog(games, WeatherTestData.Client(new ScriptedWeatherHandler(WeatherTestData.Json(WeatherTestData.Day(hour)))));
        await weather.RefreshAsync(CancellationToken.None);
        var marketplace = new QcSpotMarketplace(new InMemoryQcSpotStore(games), games, NullLogger<QcSpotMarketplace>.Instance, weather);
        Assert.IsTrue(marketplace.TryCreateListing("Pat", "1 Main St", 2, 0.5m, WeatherTestData.GameId("g"), 20m, out var error), error);
        var model = new IndexModel(marketplace, new FakeAddressGeocoder());
        var parking = new ParkingModel(marketplace);

        model.OnGet();
        parking.OnGet();

        var gameLines = model.WeatherLines(WeatherTestData.GameId("g"));
        var spotLines = WeatherDisplay.Lines(parking.OpenSpots.Single().Weather);
        CollectionAssert.AreEqual(gameLines.ToArray(), spotLines.ToArray());
        StringAssert.StartsWith(gameLines[0], "Hour 2 · 62°F · 10% chance");
        Assert.AreEqual(WeatherProvider.NoRainMessage, gameLines[1]);
    }

    [TestMethod]
    public void SeededWeatherIsNeverReachable()
    {
        var seeded = new SeededHomeGameCatalog();
        var marketplace = new QcSpotMarketplace(new InMemoryQcSpotStore(seeded), seeded, NullLogger<QcSpotMarketplace>.Instance);

        Assert.IsFalse(typeof(IWeatherForecastProvider).IsAssignableFrom(typeof(SeededHomeGameCatalog)));
        Assert.IsFalse(typeof(IWeatherForecastProvider).IsAssignableFrom(typeof(ScheduleHomeGameCatalog)));
        Assert.IsTrue(seeded.GetGames().All(game => marketplace.GetGameForecast(game.Id) is null));
    }

    [TestMethod]
    public void GameCardsAndParkingCardsBothRenderWeather()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../QC Spot"));
        var home = File.ReadAllText(Path.Combine(root, "Pages", "Index.cshtml"));
        var parking = File.ReadAllText(Path.Combine(root, "Pages", "Parking.cshtml"));

        StringAssert.Contains(home, "Model.WeatherLines(game.Id)");
        StringAssert.Contains(parking, "WeatherDisplay.Lines(spot.Weather)");
        foreach (var page in new[] { home, parking })
        {
            Assert.IsFalse(page.Contains("Weather updates are available on parking listings"));
            // Screen readers ignore aria-label on <p>; the cards use a visually hidden prefix instead.
            Assert.AreEqual(1, page.Split("<span class=\"visually-hidden\">Game-time weather:</span>").Length - 1);
            Assert.IsFalse(page.Contains("aria-label=\"Game-time weather\""));
        }
    }
}
