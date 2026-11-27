using QC_Spot.Services;

namespace QC_Spot.Tests.Services;

[TestClass]
public sealed class HomeGameIdentityTests
{
    [TestMethod]
    public void SameProviderEventHasStableId()
    {
        Assert.AreEqual(HomeGameIdentity.Create("mlb-reds", "123"), HomeGameIdentity.Create("mlb-reds", "123"));
    }

    [TestMethod]
    public void DifferentProvidersDoNotCollide()
    {
        Assert.AreNotEqual(HomeGameIdentity.Create("mlb-reds", "123"), HomeGameIdentity.Create("espn-bengals", "123"));
    }
}
