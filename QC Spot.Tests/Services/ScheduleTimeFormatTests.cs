using QC_Spot.Services;

namespace QC_Spot.Tests.Services;

[TestClass]
public sealed class ScheduleTimeFormatTests
{
    [TestMethod]
    public void FormatsDaylightTimeInSpecifiedFormat()
    {
        // 2027-04-04 23:10 UTC is 7:10 PM EDT (UTC-4).
        Assert.AreEqual("Sun, Apr 4 · 7:10 PM ET", ScheduleTime.FormatEastern(new DateTimeOffset(2027, 4, 4, 23, 10, 0, TimeSpan.Zero)));
    }

    [TestMethod]
    public void FormatsStandardTimeInSpecifiedFormat()
    {
        // 2027-12-05 18:00 UTC is 1:00 PM EST (UTC-5).
        Assert.AreEqual("Sun, Dec 5 · 1:00 PM ET", ScheduleTime.FormatEastern(new DateTimeOffset(2027, 12, 5, 18, 0, 0, TimeSpan.Zero)));
    }

    [TestMethod]
    public void EasternDateUsesEasternCalendarDay()
    {
        // 02:00 UTC on Apr 5 is still Apr 4 in Cincinnati.
        Assert.AreEqual("Apr 4 ET", ScheduleTime.FormatEasternDate(new DateTimeOffset(2027, 4, 5, 2, 0, 0, TimeSpan.Zero)));
    }

    [TestMethod]
    public void HomePageGameCardsUseFormatterAndShowHomeStatus()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../QC Spot"));
        var page = File.ReadAllText(Path.Combine(root, "Pages", "Index.cshtml"));

        StringAssert.Contains(page, "ScheduleTime.FormatEastern(game.Start)");
        StringAssert.Contains(page, ">Home</span>");
        StringAssert.Contains(page, "<article");
        Assert.IsFalse(page.Contains("zzz"), "Game times must not include a UTC offset.");
    }
}
