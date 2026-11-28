namespace QC_Spot.Services;

public sealed class GeocoderOptions
{
    public string BaseUrl { get; set; } = "https://geocoding.geo.census.gov/geocoder";
    public int TimeoutSeconds { get; set; } = 4;

    // The configured timeout is used as is; a missing, zero, or negative value can't disable it.
    public static TimeSpan RequestTimeout(GeocoderOptions options) =>
        TimeSpan.FromSeconds(Math.Max(1, options.TimeoutSeconds));
}
