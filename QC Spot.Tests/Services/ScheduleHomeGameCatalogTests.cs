using Microsoft.EntityFrameworkCore;
using QC_Spot.Models;
using QC_Spot.Services;

namespace QC_Spot.Tests.Services;

[TestClass]
public sealed class ScheduleHomeGameCatalogTests
{
    [TestMethod]
    public async Task ValidEmptyReplacesProviderSnapshotButFailureRetainsItAndRefreshIsRateLimited()
    {
        var now = new DateTimeOffset(2027, 4, 1, 12, 0, 0, TimeSpan.Zero);
        var provider = new FakeScheduleProvider(ScheduleProviders.Reds, call => call switch
        {
            1 => Task.FromResult<IReadOnlyList<ExternalGame>>(new[] { ScheduleTestData.Game(start: now.AddDays(1)) }),
            2 => Task.FromResult<IReadOnlyList<ExternalGame>>(Array.Empty<ExternalGame>()),
            _ => throw new HttpRequestException("feed unavailable")
        });
        var clock = new FixedTimeProvider(now);
        var catalog = new ScheduleHomeGameCatalog(new SeededHomeGameCatalog(), new[] { provider }, timeProvider: clock);

        await catalog.RefreshAsync(CancellationToken.None);
        Assert.IsTrue(catalog.GetGames().Any(game => game.SourceGameId == "1" && game.IsActive));

        clock.Current = now.AddMinutes(16);
        await catalog.RefreshAsync(CancellationToken.None);
        Assert.IsTrue(catalog.GetGames().Any(game => game.SourceGameId == "1" && !game.IsActive));
        Assert.AreEqual(2, provider.Calls);

        await catalog.RefreshAsync(CancellationToken.None);
        Assert.AreEqual(2, provider.Calls);
    }

    [TestMethod]
    public async Task SnapshotSurvivesNewCatalogInstanceAndLegacyIdRemainsResolvable()
    {
        await using var connection = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<QC_Spot.Data.QcSpotDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var anchor = new QC_Spot.Data.QcSpotDbContext(options);
        anchor.Database.EnsureCreated();
        var factory = new TestDbContextFactory(options);
        var now = new DateTimeOffset(2027, 4, 1, 12, 0, 0, TimeSpan.Zero);
        var game = ScheduleTestData.Game(start: now.AddDays(2));
        var first = new ScheduleHomeGameCatalog(new SeededHomeGameCatalog(), Array.Empty<IScheduleProviderClient>(), factory, new FixedTimeProvider(now));

        await first.ApplySuccessfulSnapshotAsync(ScheduleProviders.Reds, new[] { game }, now, CancellationToken.None);
        var restored = new ScheduleHomeGameCatalog(new SeededHomeGameCatalog(), Array.Empty<IScheduleProviderClient>(), factory, new FixedTimeProvider(now));

        Assert.IsTrue(restored.GetGames().Any(item => item.Id == HomeGameIdentity.Create(ScheduleProviders.Reds, "1") && item.IsActive));
        Assert.IsTrue(restored.GetGames().Any(item => item.Id == SeededHomeGameCatalog.RedsGameId));
    }

    [TestMethod]
    public async Task StaleStateBeginsAfterTwentyFourHours()
    {
        var original = new DateTimeOffset(2027, 4, 1, 12, 0, 0, TimeSpan.Zero);
        var later = original.AddHours(24).AddSeconds(1);
        var catalog = new ScheduleHomeGameCatalog(new SeededHomeGameCatalog(), Array.Empty<IScheduleProviderClient>(), timeProvider: new FixedTimeProvider(original));
        await catalog.ApplySuccessfulSnapshotAsync(ScheduleProviders.Reds, new[] { ScheduleTestData.Game(start: original.AddDays(1)) }, original, CancellationToken.None);

        catalog.MarkStale(later);

        Assert.IsTrue(catalog.GetGames().Single(item => item.SourceGameId == "1").IsStale);
    }
}
