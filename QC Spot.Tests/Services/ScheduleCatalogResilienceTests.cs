using System.Net;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using QC_Spot.Data;
using QC_Spot.Models;
using QC_Spot.Services;

namespace QC_Spot.Tests.Services;

[TestClass]
public sealed class ScheduleCatalogResilienceTests
{
    private static readonly DateTimeOffset Now = new(2027, 4, 1, 12, 0, 0, TimeSpan.Zero);

    private static IReadOnlyList<ExternalGame> One(string id = "1") => new[] { ScheduleTestData.Game(id: id, start: Now.AddDays(1)) };

    [TestMethod]
    public void SeededGamesAreRetiredButStillResolvableForExistingListings()
    {
        var catalog = new ScheduleHomeGameCatalog(new SeededHomeGameCatalog(), Array.Empty<IScheduleProviderClient>());

        var legacy = catalog.GetGames().Where(game => game.Id == SeededHomeGameCatalog.RedsGameId
            || game.Id == SeededHomeGameCatalog.BengalsGameId
            || game.Id == SeededHomeGameCatalog.FcCincinnatiGameId).ToList();

        Assert.AreEqual(3, legacy.Count);
        Assert.IsTrue(legacy.All(game => !game.IsActive));
    }

    [TestMethod]
    public void HomePageDoesNotShowSeededGames()
    {
        var catalog = new ScheduleHomeGameCatalog(new SeededHomeGameCatalog(), Array.Empty<IScheduleProviderClient>());
        var marketplace = new QcSpotMarketplace(new InMemoryQcSpotStore(catalog), catalog, NullLogger<QcSpotMarketplace>.Instance);

        Assert.AreEqual(0, marketplace.GetUpcomingGames().Count);
    }

    [TestMethod]
    public async Task CanceledGameIsStoredInactiveAndHidden()
    {
        var catalog = new ScheduleHomeGameCatalog(new SeededHomeGameCatalog(), Array.Empty<IScheduleProviderClient>());
        var canceled = ScheduleTestData.Game(id: "c1", start: DateTimeOffset.UtcNow.AddDays(1)) with { IsCanceled = true };

        await catalog.ApplySuccessfulSnapshotAsync(ScheduleProviders.Reds, new[] { canceled }, DateTimeOffset.UtcNow, CancellationToken.None);

        Assert.IsFalse(catalog.GetGames().Single(game => game.SourceGameId == "c1").IsActive);
    }

    [TestMethod]
    public async Task RescheduledGameKeepsItsIdAndBecomesActiveAgain()
    {
        var catalog = new ScheduleHomeGameCatalog(new SeededHomeGameCatalog(), Array.Empty<IScheduleProviderClient>());
        var postponed = ScheduleTestData.Game(id: "r1", start: Now.AddDays(1)) with { IsCanceled = true };
        var rescheduled = ScheduleTestData.Game(id: "r1", start: Now.AddDays(3));

        await catalog.ApplySuccessfulSnapshotAsync(ScheduleProviders.Reds, new[] { postponed }, Now, CancellationToken.None);
        await catalog.ApplySuccessfulSnapshotAsync(ScheduleProviders.Reds, new[] { rescheduled }, Now.AddMinutes(16), CancellationToken.None);

        var game = catalog.GetGames().Single(item => item.SourceGameId == "r1");
        Assert.AreEqual(HomeGameIdentity.Create(ScheduleProviders.Reds, "r1"), game.Id);
        Assert.IsTrue(game.IsActive);
        Assert.AreEqual(Now.AddDays(3), game.Start);
    }

    [TestMethod]
    public async Task TransientFailureIsRetriedOnceAndThenSucceeds()
    {
        var provider = new FakeScheduleProvider(ScheduleProviders.Reds, call => call == 1
            ? throw new HttpRequestException("temporary")
            : Task.FromResult(One()));
        var catalog = new ScheduleHomeGameCatalog(new SeededHomeGameCatalog(), new[] { provider }, timeProvider: new FixedTimeProvider(Now));

        await catalog.RefreshAsync(CancellationToken.None);

        Assert.AreEqual(2, provider.Calls);
        Assert.IsTrue(catalog.GetGames().Any(game => game.SourceGameId == "1" && game.IsActive));
    }

    [TestMethod]
    public async Task TwoFailuresKeepPreviousSnapshotAndRetryOnlyOnce()
    {
        var provider = new FakeScheduleProvider(ScheduleProviders.Reds, call => call == 1
            ? Task.FromResult(One())
            : throw new HttpRequestException("down"));
        var clock = new FixedTimeProvider(Now);
        var catalog = new ScheduleHomeGameCatalog(new SeededHomeGameCatalog(), new[] { provider }, timeProvider: clock);
        await catalog.RefreshAsync(CancellationToken.None);

        clock.Current = Now.AddMinutes(16);
        await catalog.RefreshAsync(CancellationToken.None);

        Assert.AreEqual(3, provider.Calls); // 1 success + first attempt + exactly one retry
        Assert.IsTrue(catalog.GetGames().Any(game => game.SourceGameId == "1" && game.IsActive));
    }

    [TestMethod]
    public async Task SchemaInvalidResponseKeepsPreviousSnapshot()
    {
        var provider = new FakeScheduleProvider(ScheduleProviders.Reds, call => call == 1
            ? Task.FromResult(One())
            : throw new JsonException("missing dates"));
        var clock = new FixedTimeProvider(Now);
        var catalog = new ScheduleHomeGameCatalog(new SeededHomeGameCatalog(), new[] { provider }, timeProvider: clock);
        await catalog.RefreshAsync(CancellationToken.None);

        clock.Current = Now.AddMinutes(16);
        await catalog.RefreshAsync(CancellationToken.None);

        Assert.IsTrue(catalog.GetGames().Any(game => game.SourceGameId == "1" && game.IsActive));
    }

    [TestMethod]
    public async Task HttpTimeoutIsTreatedAsFailureAndRetried()
    {
        var handler = new SlowHandler();
        var client = new HttpClient(handler) { Timeout = TimeSpan.FromMilliseconds(50) };
        var reds = new MlbRedsScheduleClient(client, NullLogger<MlbRedsScheduleClient>.Instance);
        var catalog = new ScheduleHomeGameCatalog(new SeededHomeGameCatalog(), new IScheduleProviderClient[] { reds }, timeProvider: new FixedTimeProvider(Now));

        await catalog.RefreshAsync(CancellationToken.None);

        Assert.AreEqual(2, handler.Calls);
        Assert.IsFalse(catalog.GetGames().Any(game => game.Source == ScheduleProviders.Reds));
    }

    [TestMethod]
    public async Task UnexpectedFailureInOneProviderDoesNotStopOthers()
    {
        var broken = new FakeScheduleProvider(ScheduleProviders.Bengals, _ => throw new InvalidOperationException("bug"));
        var healthy = new FakeScheduleProvider(ScheduleProviders.Reds, _ => Task.FromResult(One()));
        var catalog = new ScheduleHomeGameCatalog(new SeededHomeGameCatalog(), new IScheduleProviderClient[] { broken, healthy }, timeProvider: new FixedTimeProvider(Now));

        await catalog.RefreshAsync(CancellationToken.None);

        Assert.AreEqual(1, broken.Calls); // non-transient errors are not retried
        Assert.IsTrue(catalog.GetGames().Any(game => game.SourceGameId == "1" && game.IsActive));
    }

    [TestMethod]
    public async Task FailureIsRecordedInRefreshStateWithoutDetails()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<QcSpotDbContext>().UseSqlite(connection).Options;
        await using var anchor = new QcSpotDbContext(options);
        anchor.Database.EnsureCreated();
        var provider = new FakeScheduleProvider(ScheduleProviders.Reds, _ => throw new HttpRequestException("https://secret.example/token=abc"));
        var catalog = new ScheduleHomeGameCatalog(new SeededHomeGameCatalog(), new[] { provider }, new TestDbContextFactory(options), new FixedTimeProvider(Now));

        await catalog.RefreshAsync(CancellationToken.None);

        await using var db = new QcSpotDbContext(options);
        var state = db.ProviderRefreshStates.Single(item => item.Provider == ScheduleProviders.Reds);
        Assert.AreEqual(nameof(HttpRequestException), state.LastError);
        Assert.AreEqual(Now, state.LastAttemptedUtc);
        Assert.IsNull(state.LastSuccessfulUtc);
    }

    private sealed class SlowHandler : HttpMessageHandler
    {
        public int Calls { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        }
    }
}
