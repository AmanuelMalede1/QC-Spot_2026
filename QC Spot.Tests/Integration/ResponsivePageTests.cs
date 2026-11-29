namespace QC_Spot.Tests.Integration;

[TestClass]
public sealed class ResponsivePageTests
{
    [TestMethod]
    [DataRow("Index.cshtml")]
    [DataRow("Parking.cshtml")]
    [DataRow("Cancel.cshtml")]
    [DataRow("Rate.cshtml")]
    [DataRow("Privacy.cshtml")]
    public void EveryPageRetainsResponsiveAndAccessibleMarkup(string pageName)
    {
        var page = ReadPage(pageName);
        var styles = File.ReadAllText(Path.Combine(Root, "wwwroot", "css", "site.css"));

        StringAssert.Contains(page, "aria-labelledby");
        StringAssert.Contains(page, "col-12");
        StringAssert.Contains(styles, "@media (max-width: 575.98px)");
    }

    [TestMethod]
    public void ParkingCardsKeepVisuallyHiddenLabels()
    {
        StringAssert.Contains(ReadPage("Parking.cshtml"), "visually-hidden");
    }

    [TestMethod]
    public void FilterBarIsAnAccessibleSearchLandmark()
    {
        // Markup-only check of the accessibility hooks; behavior (filtering, count, empty message) is tested on the
        // page model in TeamFilterPageTests. Each check looks for one attribute so reordering markup doesn't break it.
        var page = ReadPage("Parking.cshtml");
        var script = File.ReadAllText(Path.Combine(Root, "wwwroot", "js", "site.js"));

        StringAssert.Contains(page, "role=\"search\"");
        // Team pills: links built from TeamOptions that keep the sort, with the selected one marked current.
        StringAssert.Contains(page, "class=\"team-pills\"");
        StringAssert.Contains(page, "aria-label=\"Filter by team\"");
        StringAssert.Contains(page, "Model.TeamOptions");
        StringAssert.Contains(page, "asp-route-team=");
        StringAssert.Contains(page, "asp-route-sort=");
        StringAssert.Contains(page, "aria-current=");
        // Sort keeps the team, is labelled, and has a no-JavaScript Apply fallback.
        StringAssert.Contains(page, "name=\"team\"");
        StringAssert.Contains(page, "for=\"sort\"");
        StringAssert.Contains(page, "data-autosubmit=");
        StringAssert.Contains(page, "sort-apply");
        StringAssert.Contains(script, "select[data-autosubmit]");
        StringAssert.Contains(page, "@Model.SpotCountText");
        StringAssert.Contains(page, "@Model.EmptySpotsMessage");
    }

    private static string Root => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../QC Spot"));

    private static string ReadPage(string name) => File.ReadAllText(Path.Combine(Root, "Pages", name));
}
