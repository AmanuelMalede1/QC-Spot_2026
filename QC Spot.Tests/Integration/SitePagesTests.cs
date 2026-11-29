using System.Text.RegularExpressions;
using QC_Spot.Pages;

namespace QC_Spot.Tests.Integration;

// Feature 007: shared layout, navigation, privacy content, and markup quality (IS 7024 grade sheet item 10).
[TestClass]
public sealed class SitePagesTests
{
    [TestMethod]
    public void NavigationListsEveryPageInOrder()
    {
        CollectionAssert.AreEqual(
            new[] { "/Index", "/Parking", "/Cancel", "/Rate", "/Privacy" },
            SiteNavigation.Links.Select(link => link.Page).ToArray());
        CollectionAssert.AreEqual(
            new[] { "Home", "Find parking", "Cancel", "Rate", "Privacy" },
            SiteNavigation.Links.Select(link => link.Title).ToArray());
    }

    [TestMethod]
    [DataRow("/Parking", "/Parking", true)]
    [DataRow("/parking", "/Parking", true)]
    [DataRow("/Index", "/Parking", false)]
    [DataRow(null, "/Index", false)]
    public void CurrentPageIsMatchedByPath(string? currentPage, string linkPage, bool expected)
    {
        Assert.AreEqual(expected, SiteNavigation.IsCurrent(new SiteLink("Any", linkPage), currentPage));
    }

    [TestMethod]
    public void LayoutHasSkipLinkLogoNavigationStatusMessagesAndFooterLinks()
    {
        var layout = ReadPage("Shared/_Layout.cshtml");

        StringAssert.Contains(layout, "href=\"#main-content\"");
        StringAssert.Contains(layout, "<main id=\"main-content\"");
        StringAssert.Contains(layout, "src=\"~/Images/logo_QC-Spot.png\"");
        StringAssert.Contains(layout, "SiteNavigation.Links");
        StringAssert.Contains(layout, "aria-current=");
        StringAssert.Contains(layout, "<partial name=\"_StatusMessage\" />");
        // The open-spots page is routed at /open-spots.json, so the link is generated from the page, never typed.
        StringAssert.Contains(layout, "asp-page=\"/OpenSpots\"");
        Assert.IsFalse(layout.Contains("href=\"/OpenSpots\"", StringComparison.Ordinal));
        StringAssert.Contains(layout, "href=\"/neighborhood-insights.json\"");
        // Privacy is reached through the SiteNavigation links (header and footer); the copyright line links only
        // to the photo credits, so the footer doesn't list Privacy twice.
        CollectionAssert.Contains(SiteNavigation.Links.Select(link => link.Page).ToList(), "/Privacy");
        Assert.IsFalse(layout.Contains("asp-page=\"/Privacy\"", StringComparison.Ordinal));
        StringAssert.Contains(layout, "href=\"/Privacy#photo-credits\"");
    }

    [TestMethod]
    public void StatusMessagePartialShowsTempDataSuccessAsAStatus()
    {
        var partial = ReadPage("Shared/_StatusMessage.cshtml");

        StringAssert.Contains(partial, "TempData[\"Success\"]");
        StringAssert.Contains(partial, "role=\"status\"");
    }

    [TestMethod]
    public void PagesNoLongerRenderTheirOwnCopyOfTheSuccessMessage()
    {
        foreach (var page in PageFiles().Where(path => !path.EndsWith("_StatusMessage.cshtml", StringComparison.Ordinal)))
        {
            Assert.IsFalse(File.ReadAllText(page).Contains("TempData[\"Success\"]"), $"{Path.GetFileName(page)} should rely on the shared status message.");
        }
    }

    [TestMethod]
    public void HomeShowsGamesAndTheListingFormOnly()
    {
        var page = ReadPage("Index.cshtml");

        StringAssert.Contains(page, "id=\"games-heading\"");
        StringAssert.Contains(page, "Have a spot to share?");
        StringAssert.Contains(page, "asp-page-handler=\"List\"");
        Assert.IsFalse(page.Contains("Reservation.", StringComparison.Ordinal));
        Assert.IsFalse(page.Contains("Cancellation.", StringComparison.Ordinal));
        Assert.IsFalse(page.Contains("Rating.", StringComparison.Ordinal));
        Assert.IsFalse(page.Contains("neighborhood-insights-heading", StringComparison.Ordinal));
    }

    [TestMethod]
    public void PrivacyPageCoversDataPublicViewServicesCookiesRetentionAndContact()
    {
        var page = ReadPage("Privacy.cshtml");

        foreach (var text in new[]
        {
            "What we collect", "license plate", "email address", "map coordinates",
            "What other people can see", "We never show names, email addresses, or license plates",
            "US Census Bureau Geocoder", "National Weather Service", "Metro Biz Advisor", "MLB Stats API and ESPN",
            "Cookies", "do not use analytics",
            "How long we keep it", "GitHub repository"
        })
        {
            StringAssert.Contains(page, text);
        }
        Assert.IsFalse(page.Contains("Use this page to detail your site's privacy policy"));
    }

    [TestMethod]
    public void EveryPhotoIsUsedAndCreditedOnThePrivacyPage()
    {
        var privacy = ReadPage("Privacy.cshtml");
        var credits = privacy[privacy.IndexOf("id=\"photo-credits\"", StringComparison.Ordinal)..];
        var photos = Directory.GetFiles(Path.Combine(Root, "wwwroot", "Images"), "*.jpg");
        var allPages = string.Join("\n", PageFiles().Select(File.ReadAllText));

        Assert.IsTrue(photos.Length > 0);
        Assert.AreEqual(photos.Length, Regex.Matches(credits, "<li>").Count, "Each photo needs one credit line.");
        foreach (var photo in photos)
        {
            StringAssert.Contains(allPages, $"~/Images/{Path.GetFileName(photo)}");
        }
    }

    [TestMethod]
    public void EveryPhotoStaysSmallEnoughForPhones()
    {
        // SC-005: total photo weight on any page stays under 600 KB; the largest page (Home) uses two photos.
        foreach (var photo in Directory.GetFiles(Path.Combine(Root, "wwwroot", "Images"), "*.jpg"))
        {
            Assert.IsTrue(new FileInfo(photo).Length < 300 * 1024, $"{Path.GetFileName(photo)} is too large.");
        }
    }

    [TestMethod]
    public void ThemeUsesContrastCheckedColors()
    {
        var css = File.ReadAllText(Path.Combine(Root, "wwwroot", "css", "site.css")).Replace("\r\n", "\n");

        // Research R6: Bootstrap's #6c757d (4.42:1) and the old #0077cc link (4.38:1) failed AA on the page background.
        StringAssert.Contains(css, "--bs-secondary-color: var(--qc-muted)");
        StringAssert.Contains(css, "--qc-muted: #5a6472");
        StringAssert.Contains(css, "--qc-link: #0b5cad");
        Assert.IsFalse(css.Contains("color: #0077cc", StringComparison.OrdinalIgnoreCase));
        // Gold text (1.7:1 on white) is only allowed on the navy hero.
        var eyebrow = Regex.Match(css, "\\n\\.eyebrow \\{[^}]*\\}").Value;
        StringAssert.Contains(eyebrow, "var(--qc-teal)");
        StringAssert.Contains(css, ".hero .eyebrow {\n  color: var(--qc-gold);");
    }

    [TestMethod]
    public void ImagesHaveAltWidthHeightAndAreSelfClosed()
    {
        foreach (var file in PageFiles())
        {
            foreach (Match tag in Regex.Matches(File.ReadAllText(file), "<img\\b[^>]*>"))
            {
                var name = Path.GetFileName(file);
                StringAssert.Contains(tag.Value, "alt=\"", $"{name}: {tag.Value}");
                StringAssert.Contains(tag.Value, "width=\"", $"{name}: {tag.Value}");
                StringAssert.Contains(tag.Value, "height=\"", $"{name}: {tag.Value}");
                StringAssert.EndsWith(tag.Value, "/>", $"{name}: {tag.Value}");
            }
        }
    }

    [TestMethod]
    public void MarkupIsXhtmlStyleWellFormed()
    {
        foreach (var file in PageFiles())
        {
            var name = Path.GetFileName(file);
            var text = File.ReadAllText(file);
            foreach (Match tag in Regex.Matches(text, "<(input|meta|link|br|hr)\\b[^>]*>"))
            {
                StringAssert.EndsWith(tag.Value, "/>", $"{name}: void elements must be closed: {tag.Value}");
            }
            // Only the five XML entities parse in XHTML; others such as &copy; must be numeric (&#169;).
            Assert.AreEqual(0, Regex.Matches(text, "&(?!amp;|lt;|gt;|quot;|apos;|#)[a-zA-Z]+;").Count, $"{name} uses a named entity XML does not define.");
            // Element names are lowercase (the DOCTYPE declaration is the only exception).
            Assert.AreEqual(0, Regex.Matches(text, "</?[A-Z][A-Za-z]*[\\s>/]").Count, $"{name} has an uppercase tag.");
        }
    }

    [TestMethod]
    public void LayoutDeclaresXhtmlNamespaceAndAvoidsCssIsolationAttributes()
    {
        var layout = ReadPage("Shared/_Layout.cshtml");

        var html = Regex.Match(layout, "<html\\b[^>]*>").Value;
        StringAssert.Contains(html, "xmlns=\"http://www.w3.org/1999/xhtml\"");
        StringAssert.Contains(html, "lang=\"en\"");
        StringAssert.Contains(html, "xml:lang=\"en\"");
        // CSS isolation adds a bare b-xxxxxxxxxx attribute to every element, which the W3C validator rejects
        // and which is not well-formed XML, so the project keeps all styles in wwwroot/css/site.css.
        Assert.AreEqual(0, Directory.GetFiles(Path.Combine(Root, "Pages"), "*.cshtml.css", SearchOption.AllDirectories).Length);
        Assert.IsFalse(layout.Contains("QC_Spot.styles.css", StringComparison.Ordinal));
    }

    [TestMethod]
    public void EachReserveFormUsesIdsUniqueToItsSpot()
    {
        var page = ReadPage("Parking.cshtml");

        // One reserve form per spot card: ids must include the spot id, and labels must point at them.
        foreach (var field in new[] { "ListingId", "FanName", "Email", "LicensePlate" })
        {
            StringAssert.Contains(page, $"id=\"Reservation_{field}_@spot.Id\"");
        }
        foreach (var field in new[] { "FanName", "Email", "LicensePlate" })
        {
            StringAssert.Contains(page, $"for=\"Reservation_{field}_@spot.Id\"");
        }
        Assert.IsFalse(page.Contains("<label class=\"visually-hidden\" asp-for=\"Reservation.", StringComparison.Ordinal));
    }

    [TestMethod]
    public void TimeElementsUseAMachineReadableValueTheValidatorAccepts()
    {
        var game = new QC_Spot.Models.HomeGame { Start = new DateTimeOffset(2026, 11, 29, 18, 0, 0, TimeSpan.Zero) };

        Assert.AreEqual("2026-11-29T18:00:00Z", QC_Spot.Services.ScheduleTime.MachineReadableStart(game));
        StringAssert.Contains(ReadPage("Index.cshtml"), "datetime=\"@ScheduleTime.MachineReadableStart(game)\"");
    }

    private static string Root => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../QC Spot"));

    private static string ReadPage(string name) => File.ReadAllText(Path.Combine(Root, "Pages", name));

    private static IEnumerable<string> PageFiles() =>
        Directory.GetFiles(Path.Combine(Root, "Pages"), "*.cshtml", SearchOption.AllDirectories);
}
