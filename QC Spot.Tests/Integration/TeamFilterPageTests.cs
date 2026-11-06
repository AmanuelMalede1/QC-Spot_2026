using Microsoft.Extensions.Logging.Abstractions;
using QC_Spot.Models;
using QC_Spot.Pages;
using QC_Spot.Services;

namespace QC_Spot.Tests.Integration;

[TestClass]
public sealed class TeamFilterPageTests
{
    [TestMethod]
    public void FilteredPageWithNoMatchingSpotsUsesFriendlyEmptyStateMarkup()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        marketplace.TryCreateListing("Bengals", "Bengals St", 1, .2m, catalog.GetGames()[0].Id, 20m, out _);
        var model = new IndexModel(marketplace) { Team = Team.Reds };
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../QC Spot"));

        model.OnGet();
        var page = File.ReadAllText(Path.Combine(root, "Pages", "Index.cshtml"));

        Assert.AreEqual(0, model.OpenSpots.Count);
        StringAssert.Contains(page, "No open spots for this team yet.");
    }

    [TestMethod]
    public void SupportedTeamSelectionsAndReloadsFilterSeededResults()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        foreach (var game in catalog.GetGames())
        {
            marketplace.TryCreateListing(game.DisplayTeam, $"{game.DisplayTeam} St", 1, .2m, game.Id, 20m, out _);
        }

        foreach (var value in new[] { "Reds", "Bengals", "FcCincinnati" })
        {
            var team = Enum.Parse<Team>(value, ignoreCase: true);
            var model = new IndexModel(marketplace) { Team = team };
            model.OnGet();
            var reloaded = new IndexModel(marketplace) { Team = team };
            reloaded.OnGet();

            Assert.IsTrue(model.OpenSpots.All(spot => spot.Game.Team == team));
            Assert.AreEqual(model.OpenSpots.Count, reloaded.OpenSpots.Count);
            Assert.AreEqual(team, reloaded.Team);
        }
    }

    [TestMethod]
    public void InvalidTeamSelectionFallsBackToAllTeamsResults()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        foreach (var game in catalog.GetGames())
        {
            marketplace.TryCreateListing(game.DisplayTeam, $"{game.DisplayTeam} St", 1, .2m, game.Id, 20m, out _);
        }

        var model = new IndexModel(marketplace) { Team = null };

        model.OnGet();

        Assert.AreEqual(3, model.OpenSpots.Count);
        Assert.IsNull(model.Team);
    }
}