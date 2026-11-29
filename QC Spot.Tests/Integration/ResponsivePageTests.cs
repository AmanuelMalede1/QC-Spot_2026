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
        // Markup-only check: the behavior (filtering, empty message, count) is tested in TeamFilterPageTests.
        var page = ReadPage("Parking.cshtml");
        var script = File.ReadAllText(Path.Combine(Root, "wwwroot", "js", "site.js"));

        StringAssert.Contains(page, "role=\"search\"");
        // Team pills: links built from TeamOptions that keep the sort, with the selected one marked current.
        StringAssert.Contains(page, "<ul class=\"team-pills\" aria-label=\"Filter by team\">");
        StringAssert.Contains(page, "@foreach (var option in Model.TeamOptions)");
        StringAssert.Contains(page, "asp-route-team=\"@option.Value\" asp-route-sort=\"@Model.Sort\"");
        StringAssert.Contains(page, "aria-current=");
        // Sort keeps the team, is labelled, and has a no-JavaScript Apply fallback.
        StringAssert.Contains(page, "<input type=\"hidden\" name=\"team\" value=\"@Model.TeamQuery\" />");
        StringAssert.Contains(page, "<label for=\"sort\"");
        StringAssert.Contains(page, "data-autosubmit=\"true\"");
        StringAssert.Contains(page, "sort-apply");
        StringAssert.Contains(script, "select[data-autosubmit]");
        StringAssert.Contains(page, "role=\"status\">@Model.SpotCountText");
        StringAssert.Contains(page, "role=\"status\">@Model.EmptySpotsMessage");
    }

    private static string Root => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../QC Spot"));

    private static string ReadPage(string name) => File.ReadAllText(Path.Combine(Root, "Pages", name));
}
