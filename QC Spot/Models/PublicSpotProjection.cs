namespace QC_Spot.Models;

public sealed record PublicSpotProjection(
    Guid Id,
    string Address,
    int AvailableSpaces,
    decimal WalkingDistance,
    string WalkingDistanceUnit,
    // What WalkingDistance is measured from: Fountain Square for geocoded listings (feature 005),
    // or the game's stadium for older listings whose homeowner typed in the distance.
    string DistanceFrom,
    decimal PricePerSpot,
    HomeGame Game,
    WeatherForecast? Weather,
    double? AverageRating,
    int RatingCount);

public sealed record OpenSpotsFeedResponse(IReadOnlyList<PublicSpotProjection> Spots);
