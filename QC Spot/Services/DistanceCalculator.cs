namespace QC_Spot.Services;

public static class DistanceCalculator
{
    public const double FountainSquareLatitude = 39.1018;
    public const double FountainSquareLongitude = -84.5120;
    public const double CincinnatiAreaMiles = 10;
    public const string ReferencePointName = "Fountain Square";

    public static double MilesFromFountainSquare(double latitude, double longitude)
    {
        const double earthRadiusMiles = 3958.7613;
        var latitudeDelta = ToRadians(latitude - FountainSquareLatitude);
        var longitudeDelta = ToRadians(longitude - FountainSquareLongitude);
        var firstLatitude = ToRadians(FountainSquareLatitude);
        var secondLatitude = ToRadians(latitude);
        var haversine = Math.Pow(Math.Sin(latitudeDelta / 2), 2) +
                        Math.Cos(firstLatitude) * Math.Cos(secondLatitude) * Math.Pow(Math.Sin(longitudeDelta / 2), 2);

        return earthRadiusMiles * 2 * Math.Atan2(Math.Sqrt(haversine), Math.Sqrt(1 - haversine));
    }

    public static bool IsWithinCincinnatiArea(double latitude, double longitude) =>
        MilesFromFountainSquare(latitude, longitude) <= CincinnatiAreaMiles;

    private static double ToRadians(double degrees) => degrees * Math.PI / 180;
}
