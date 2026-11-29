using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using QC_Spot.Models;
using QC_Spot.Pages;
using QC_Spot.Services;
using QC_Spot.Tests.Pages;

namespace QC_Spot.Tests.Integration;

[TestClass]
public sealed class TeamFilterPageTests
{
    [TestMethod]
    public void MarketplaceFiltersOpenListingsByTeamAndKeepsClosestFirstOrder()
    {
        var (catalog, marketplace) = CreateMarketplace();
        var games = catalog.GetGames();
        marketplace.TryCreateListing("Reds far", "Reds Far St", 2, 1.5m, games[1].Id, 20m, out _);
        marketplace.TryCreateListing("Reds near", "Reds Near St", 2, .5m, games[1].Id, 20m, out _);
        marketplace.TryCreateListing("Bengals", "Bengals St", 2, .1m, games[0].Id, 20m, out _);
        marketplace.TryCreateListing("Completed", "Completed St", 1, .2m, games[2].Id, 20m, out _);
        games[2].Start = DateTimeOffset.Now.AddMinutes(-1);

        var reds = marketplace.GetOpenListings(Team.Reds);

        CollectionAssert.AreEqual(new[] { "Reds Near St", "Reds Far St" }, reds.Select(listing => listing.Address).ToArray());
    }

    [TestMethod]
    public void MarketplaceCanFilterByTeamAndSortByPriceTogether()
    {
        var (catalog, marketplace) = CreateMarketplace();
        var games = catalog.GetGames();
        marketplace.TryCreateListing("Reds cheap", "Reds Cheap St", 1, 1.5m, games[1].Id, 10m, out _);
        marketplace.TryCreateListing("Reds pricey", "Reds Pricey St", 1, .5m, games[1].Id, 30m, out _);
        marketplace.TryCreateListing("Bengals", "Bengals St", 1, .1m, games[0].Id, 5m, out _);

        var spots = marketplace.GetOpenSpotProjections(Team.Reds, SpotSortOrder.PriceLowToHigh);

        CollectionAssert.AreEqual(new[] { "Reds Cheap St", "Reds Pricey St" }, spots.Select(spot => spot.Address).ToArray());
    }

    [TestMethod]
    public void ParkingPageFiltersSelectedTeamAndHomeKeepsUpcomingGamesUnfiltered()
    {
        var (model, home) = CreatePagesWithOneSpotPerTeam();
        model.TeamQuery = "Reds";

        model.OnGet();
        home.OnGet();

        Assert.AreEqual(Team.Reds, model.SelectedTeam);
        Assert.IsTrue(model.OpenSpots.Count > 0);
        Assert.IsTrue(model.OpenSpots.All(spot => spot.Game.Team == Team.Reds));
        Assert.AreEqual(3, home.UpcomingGames.Count);
    }

    [TestMethod]
    [DataRow("Reds", Team.Reds)]
    [DataRow("reds", Team.Reds)]
    [DataRow(" Bengals ", Team.Bengals)]
    [DataRow("FcCincinnati", Team.FcCincinnati)]
    [DataRow("fccincinnati", Team.FcCincinnati)]
    public void ParseTeamAcceptsTeamNamesFromTheUrl(string value, Team expected)
    {
        Assert.AreEqual(expected, ParkingModel.ParseTeam(value));
    }

    [TestMethod]
    [DataRow("Lakers")]
    [DataRow("5")]
    [DataRow("1")]
    [DataRow("")]
    [DataRow(null)]
    public void ParseTeamRejectsUnknownOrNumericValues(string? value)
    {
        Assert.IsNull(ParkingModel.ParseTeam(value));
    }

    [TestMethod]
    public void UnknownTeamInUrlFallsBackToAllTeamsAndIsCleanedUp()
    {
        var (model, _) = CreatePagesWithOneSpotPerTeam();
        model.TeamQuery = "Lakers";

        model.OnGet();

        Assert.IsNull(model.SelectedTeam);
        Assert.IsNull(model.TeamQuery);
        Assert.AreEqual(3, model.OpenSpots.Count);
        Assert.IsTrue(model.ModelState.IsValid);
    }

    [TestMethod]
    public void EmptyStateMessageDependsOnWhetherATeamIsSelected()
    {
        var (catalog, marketplace) = CreateMarketplace();
        var bengalsGame = catalog.GetGames().Single(game => game.Team == Team.Bengals);
        marketplace.TryCreateListing("Bengals", "Bengals St", 1, .2m, bengalsGame.Id, 20m, out _);

        var redsPage = new ParkingModel(marketplace) { TeamQuery = "Reds" };
        redsPage.OnGet();
        var emptyPage = new ParkingModel(CreateMarketplace().Marketplace);
        emptyPage.OnGet();

        Assert.AreEqual(0, redsPage.OpenSpots.Count);
        Assert.AreEqual("No open spots for this team yet.", redsPage.EmptySpotsMessage);
        Assert.AreEqual(0, emptyPage.OpenSpots.Count);
        Assert.AreEqual("No open spots are listed yet. Check back soon.", emptyPage.EmptySpotsMessage);
    }

    [TestMethod]
    [DataRow("?team=reds", "reds")]
    [DataRow("?team=Lakers&sort=price-asc", "Lakers")]
    public void OldFilteredHomeLinksKeepTheTeamOnTheWayToFindParking(string query, string expectedTeam)
    {
        var (_, home) = CreatePagesWithOneSpotPerTeam();
        PageModelTestContext.AttachGet(home, query);

        var result = home.OnGet() as RedirectToPageResult;

        Assert.IsNotNull(result);
        Assert.AreEqual("/Parking", result.PageName);
        Assert.AreEqual(expectedTeam, result.RouteValues?["team"]);
    }

    [TestMethod]
    public void HomeGameCardsCountEveryTeamsOpenSpots()
    {
        var (_, home) = CreatePagesWithOneSpotPerTeam();

        home.OnGet();

        Assert.IsTrue(home.UpcomingGames.All(game => home.OpenCount(game.Id) == 1));
    }

    [TestMethod]
    public void SpotCountNamesTheSelectedTeamAndPluralizes()
    {
        var (all, _) = CreatePagesWithOneSpotPerTeam();
        all.OnGet();
        var (reds, _) = CreatePagesWithOneSpotPerTeam();
        reds.TeamQuery = "Reds";
        reds.OnGet();
        var empty = new ParkingModel(CreateMarketplace().Marketplace) { TeamQuery = "FcCincinnati" };
        empty.OnGet();

        Assert.AreEqual("3 spots", all.SpotCountText);
        Assert.AreEqual("1 Reds spot", reds.SpotCountText);
        Assert.AreEqual("0 FC Cincinnati spots", empty.SpotCountText);
    }

    [TestMethod]
    public void TeamOptionsAreBuiltFromTheTeamEnum()
    {
        var model = new ParkingModel(CreateMarketplace().Marketplace);

        Assert.AreEqual(Enum.GetValues<Team>().Length, model.TeamOptions.Count);
        var fcCincinnati = model.TeamOptions.Single(option => option.Value == nameof(Team.FcCincinnati));
        Assert.AreEqual("FC Cincinnati", fcCincinnati.Text);
    }

    [TestMethod]
    public void FilteredParkingPageLoadsWithinThreeSeconds()
    {
        var (model, _) = CreatePagesWithOneSpotPerTeam();
        model.TeamQuery = "Reds";
        var stopwatch = Stopwatch.StartNew();

        model.OnGet();

        stopwatch.Stop();
        Assert.IsTrue(stopwatch.Elapsed < TimeSpan.FromSeconds(3));
    }

    private static (SeededHomeGameCatalog Catalog, QcSpotMarketplace Marketplace) CreateMarketplace()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        return (catalog, new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance));
    }

    private static (ParkingModel Parking, IndexModel Home) CreatePagesWithOneSpotPerTeam()
    {
        var (catalog, marketplace) = CreateMarketplace();
        foreach (var game in catalog.GetGames())
        {
            marketplace.TryCreateListing(game.DisplayTeam, $"{game.DisplayTeam} St", 1, .2m, game.Id, 20m, out _);
        }
        return (new ParkingModel(marketplace), new IndexModel(marketplace, new FakeAddressGeocoder()));
    }
}
