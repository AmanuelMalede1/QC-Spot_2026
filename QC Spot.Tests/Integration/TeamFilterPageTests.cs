using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Primitives;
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
    public void HomePageFiltersSelectedTeamAndKeepsUpcomingGamesUnfiltered()
    {
        var model = CreatePageWithOneSpotPerTeam();
        model.TeamQuery = "Reds";

        model.OnGet();

        Assert.AreEqual(Team.Reds, model.SelectedTeam);
        Assert.IsTrue(model.OpenSpots.Count > 0);
        Assert.IsTrue(model.OpenSpots.All(spot => spot.Game.Team == Team.Reds));
        Assert.AreEqual(3, model.UpcomingGames.Count);
    }

    [TestMethod]
    [DataRow("Reds", Team.Reds)]
    [DataRow("reds", Team.Reds)]
    [DataRow(" Bengals ", Team.Bengals)]
    [DataRow("FcCincinnati", Team.FcCincinnati)]
    [DataRow("fccincinnati", Team.FcCincinnati)]
    public void ParseTeamAcceptsTeamNamesFromTheUrl(string value, Team expected)
    {
        Assert.AreEqual(expected, IndexModel.ParseTeam(value));
    }

    [TestMethod]
    [DataRow("Lakers")]
    [DataRow("5")]
    [DataRow("1")]
    [DataRow("")]
    [DataRow(null)]
    public void ParseTeamRejectsUnknownOrNumericValues(string? value)
    {
        Assert.IsNull(IndexModel.ParseTeam(value));
    }

    [TestMethod]
    public void UnknownTeamInUrlFallsBackToAllTeamsAndIsCleanedUp()
    {
        var model = CreatePageWithOneSpotPerTeam();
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

        var redsPage = new IndexModel(marketplace, new FakeAddressGeocoder()) { TeamQuery = "Reds" };
        redsPage.OnGet();
        var emptyPage = new IndexModel(CreateMarketplace().Marketplace, new FakeAddressGeocoder());
        emptyPage.OnGet();

        Assert.AreEqual(0, redsPage.OpenSpots.Count);
        Assert.AreEqual("No open spots for this team yet.", redsPage.EmptySpotsMessage);
        Assert.AreEqual(0, emptyPage.OpenSpots.Count);
        Assert.AreEqual("No open spots are listed yet. Check back soon.", emptyPage.EmptySpotsMessage);
    }

    [TestMethod]
    [DataRow("reds", "Reds")]
    [DataRow("Lakers", null)]
    [DataRow(null, null)]
    public async Task ListingRedirectKeepsTeamFilterAndSort(string? postedTeam, string? expectedTeam)
    {
        var (catalog, marketplace) = CreateMarketplace();
        var values = new Dictionary<string, StringValues>
        {
            ["Listing.HomeownerName"] = "Host",
            ["Listing.Address"] = "123 Main St",
            ["Listing.TotalSpaces"] = "1",
            ["Listing.WalkingDistance"] = "0.5",
            ["Listing.GameId"] = catalog.GetGames()[0].Id.ToString(),
            ["Listing.PricePerSpot"] = "20",
            ["sort"] = IndexModel.PriceLowToHighSort
        };
        if (postedTeam is not null) values["team"] = postedTeam;
        var model = IndexCancellationTests.CreatePageModel(marketplace, values);
        // [BindProperty] values are bound by the page pipeline, so set them as it would.
        model.Sort = IndexModel.PriceLowToHighSort;
        model.TeamQuery = postedTeam;

        var result = await model.OnPostListAsync() as RedirectToPageResult;

        Assert.IsNotNull(result);
        Assert.AreEqual(IndexModel.PriceLowToHighSort, result.RouteValues?["sort"]);
        Assert.AreEqual(expectedTeam, result.RouteValues?["team"]);
    }

    [TestMethod]
    public void GameCardCountsIgnoreTheTeamFilter()
    {
        var model = CreatePageWithOneSpotPerTeam();
        model.TeamQuery = "Reds";

        model.OnGet();

        Assert.IsTrue(model.UpcomingGames.All(game => model.OpenCount(game.Id) == 1));
    }

    [TestMethod]
    public void TeamOptionsAreBuiltFromTheTeamEnum()
    {
        var model = new IndexModel(CreateMarketplace().Marketplace, new FakeAddressGeocoder());

        Assert.AreEqual(Enum.GetValues<Team>().Length, model.TeamOptions.Count);
        var fcCincinnati = model.TeamOptions.Single(option => option.Value == nameof(Team.FcCincinnati));
        Assert.AreEqual("FC Cincinnati", fcCincinnati.Text);
    }

    [TestMethod]
    public void FilteredHomePageLoadsWithinThreeSeconds()
    {
        var model = CreatePageWithOneSpotPerTeam();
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

    private static IndexModel CreatePageWithOneSpotPerTeam()
    {
        var (catalog, marketplace) = CreateMarketplace();
        foreach (var game in catalog.GetGames())
        {
            marketplace.TryCreateListing(game.DisplayTeam, $"{game.DisplayTeam} St", 1, .2m, game.Id, 20m, out _);
        }
        return new IndexModel(marketplace, new FakeAddressGeocoder());
    }
}
