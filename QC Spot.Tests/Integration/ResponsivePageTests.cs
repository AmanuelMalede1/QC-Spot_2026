namespace QC_Spot.Tests.Integration;

[TestClass]
public sealed class ResponsivePageTests
{
    [TestMethod]
    public void HomePageRetainsResponsiveAndAccessibleMarkup()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../QC Spot"));
        var page = File.ReadAllText(Path.Combine(root, "Pages", "Index.cshtml"));
        var styles = File.ReadAllText(Path.Combine(root, "wwwroot", "css", "site.css"));

        StringAssert.Contains(page, "aria-labelledby");
        StringAssert.Contains(page, "visually-hidden");
        StringAssert.Contains(styles, "@media (max-width: 575.98px)");
    }

    [TestMethod]
    public void TeamFilterHasLabeledResponsiveGetMarkup()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../QC Spot"));
        var page = File.ReadAllText(Path.Combine(root, "Pages", "Index.cshtml"));

        StringAssert.Contains(page, "Team filter");
        StringAssert.Contains(page, "asp-for=\"Team\"");
        StringAssert.Contains(page, "method=\"get\"");
        StringAssert.Contains(page, "type=\"submit\"");
        StringAssert.Contains(page, "class=\"btn btn-primary\"");
        StringAssert.Contains(page, "All teams");
        StringAssert.Contains(page, "Bengals");
        StringAssert.Contains(page, "Reds");
        StringAssert.Contains(page, "FC Cincinnati");
    }
}
