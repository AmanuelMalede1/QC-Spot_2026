namespace QC_Spot.Models;

public enum GeocodeStatus
{
    Found,
    NotFound,
    OutsideArea,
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

    // The address was matched, but it is more than 10 miles from Fountain Square (FR-005).
    public static GeocodeResult OutsideArea(string matchedAddress, double latitude, double longitude) =>
        new(GeocodeStatus.OutsideArea, matchedAddress, latitude, longitude);

    public static GeocodeResult Unavailable() => new(GeocodeStatus.Unavailable);
}
