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
    public void FilterAndSortFormIsAnAccessibleSearchLandmark()
    {
        // Markup-only check: the behavior (filtering, empty message) is tested in TeamFilterPageTests.
        var page = ReadPage("Parking.cshtml");

        StringAssert.Contains(page, "role=\"search\"");
        StringAssert.Contains(page, "<label for=\"team\"");
        StringAssert.Contains(page, "asp-items=\"Model.TeamOptions\"");
        StringAssert.Contains(page, "role=\"status\">@Model.EmptySpotsMessage");
    }

    private static string Root => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../QC Spot"));

    private static string ReadPage(string name) => File.ReadAllText(Path.Combine(Root, "Pages", name));
}
