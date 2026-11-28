namespace QC_Spot.Models;

public enum GeocodeStatus
{
    Found,
    NotFound,
    Unavailable
}

public sealed record GeocodeResult(
    GeocodeStatus Status,
    string? MatchedAddress = null,
    double? Latitude = null,
    double? Longitude = null)
{
    public static GeocodeResult Found(string matchedAddress, double latitude, double longitude) =>
        new(GeocodeStatus.Found, matchedAddress, latitude, longitude);

    public static GeocodeResult NotFound() => new(GeocodeStatus.NotFound);

    public static GeocodeResult Unavailable() => new(GeocodeStatus.Unavailable);
}
