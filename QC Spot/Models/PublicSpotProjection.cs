namespace QC_Spot.Models;

public sealed record PublicSpotProjection(
    Guid Id,
    string Address,
    int AvailableSpaces,
    decimal WalkingDistance,
    string WalkingDistanceUnit,
    decimal PricePerSpot,
    HomeGame Game,
    WeatherForecast? Weather,
    double? AverageRating,
    int RatingCount);

public sealed record OpenSpotsFeedResponse(IReadOnlyList<PublicSpotProjection> Spots);
