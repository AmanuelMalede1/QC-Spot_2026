using QC_Spot.Services;

namespace QC_Spot.Tests.Services;

[TestClass]
public sealed class DistanceCalculatorTests
{
    [TestMethod]
    public void FountainSquareIsZeroMilesAndInsideArea()
    {
        Assert.AreEqual(0, DistanceCalculator.MilesFromFountainSquare(DistanceCalculator.FountainSquareLatitude, DistanceCalculator.FountainSquareLongitude), 0.001);
        Assert.IsTrue(DistanceCalculator.IsWithinCincinnatiArea(DistanceCalculator.FountainSquareLatitude, DistanceCalculator.FountainSquareLongitude));
    }

    [TestMethod]
    public void TenMilesOrLessIsInsideAndBeyondTenMilesIsOutside()
    {
        var latitudeAtTenMiles = DistanceCalculator.FountainSquareLatitude + 9.5 / 69.0;
        var latitudeBeyondTenMiles = DistanceCalculator.FountainSquareLatitude + 10.5 / 69.0;

        Assert.IsTrue(DistanceCalculator.IsWithinCincinnatiArea(latitudeAtTenMiles, DistanceCalculator.FountainSquareLongitude));
        Assert.IsFalse(DistanceCalculator.IsWithinCincinnatiArea(latitudeBeyondTenMiles, DistanceCalculator.FountainSquareLongitude));
    }
}
