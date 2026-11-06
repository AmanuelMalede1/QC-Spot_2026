using Microsoft.Extensions.Logging.Abstractions;
using QC_Spot.Models;
using QC_Spot.Pages;
using QC_Spot.Services;
using System.Diagnostics;

namespace QC_Spot.Tests.Pages;

[TestClass]
public sealed class IndexAvailabilityTests
{
    [TestMethod]
    public void HomePageUsesDistanceOrderedOpenSpots()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var game = catalog.GetGames()[0];
        marketplace.TryCreateListing("Far", "Far St", 1, 2m, game.Id, 20m, out _);
        marketplace.TryCreateListing("Near", "Near St", 1, .2m, game.Id, 20m, out _);
        var model = new IndexModel(marketplace);

        model.OnGet();

        Assert.AreEqual("Near St", model.OpenSpots[0].Address);
        Assert.AreEqual(2, model.OpenCount(game.Id));
    }

    [TestMethod]
    public void MarketplaceFiltersOpenListingsByTeamAndKeepsClosestFirstOrder()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var games = catalog.GetGames();

        marketplace.TryCreateListing("Reds far", "Reds Far St", 2, 1.5m, games[1].Id, 20m, out _);
        marketplace.TryCreateListing("Reds near", "Reds Near St", 2, .5m, games[1].Id, 20m, out _);
        marketplace.TryCreateListing("Bengals", "Bengals St", 2, .1m, games[0].Id, 20m, out _);
        marketplace.TryCreateListing("Completed", "Completed St", 1, .2m, games[2].Id, 20m, out _);
        games[2].Start = DateTimeOffset.Now.AddMinutes(-1);

        var reds = marketplace.GetOpenListings(Team.Reds);

        Assert.AreEqual(2, reds.Count);
        CollectionAssert.AreEqual(new[] { "Reds Near St", "Reds Far St" }, reds.Select(listing => listing.Address).ToArray());
        Assert.IsTrue(reds.All(listing => games.Single(game => game.Id == listing.HomeGameId).Team == Team.Reds));
    }

    [TestMethod]
    public void HomePageFiltersSelectedTeamAndKeepsUpcomingGamesUnfiltered()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var games = catalog.GetGames();

        marketplace.TryCreateListing("Bengals", "Bengals St", 1, .1m, games[0].Id, 20m, out _);
        marketplace.TryCreateListing("Reds", "Reds St", 1, .2m, games[1].Id, 20m, out _);
        var model = new IndexModel(marketplace) { Team = Team.Reds };

        model.OnGet();

        Assert.AreEqual(1, model.OpenSpots.Count);
        Assert.AreEqual(Team.Reds, model.OpenSpots[0].Game.Team);
        Assert.AreEqual(3, model.UpcomingGames.Count);
    }

    [TestMethod]
    public void MissingOrUnsupportedTeamFallsBackToAllOpenSpots()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        foreach (var game in catalog.GetGames())
        {
            marketplace.TryCreateListing(game.DisplayTeam, $"{game.DisplayTeam} St", 1, game.Team switch
            {
                Team.Bengals => .1m,
                Team.Reds => .2m,
                _ => .3m
            }, game.Id, 20m, out _);
        }

        var model = new IndexModel(marketplace) { Team = null };

        model.OnGet();

        Assert.AreEqual(3, model.OpenSpots.Count);
        Assert.IsNull(model.Team);
    }

    [TestMethod]
    public void SelectedTeamRemainsBoundWhenPageReloads()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);

        var model = new IndexModel(marketplace) { Team = Team.FcCincinnati };
        model.OnGet();
        var reloaded = new IndexModel(marketplace) { Team = model.Team };
        reloaded.OnGet();

        Assert.AreEqual(Team.FcCincinnati, reloaded.Team);
    }

    [TestMethod]
    public void FilteredHomePageLoadsWithinThreeSeconds()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var model = new IndexModel(marketplace) { Team = Team.Reds };
        var stopwatch = Stopwatch.StartNew();

        model.OnGet();

        stopwatch.Stop();
        Assert.IsTrue(stopwatch.Elapsed < TimeSpan.FromSeconds(3));
    }
}
