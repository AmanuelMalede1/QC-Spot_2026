namespace QC_Spot.Services;

public sealed class GeocoderOptions
{
    public string BaseUrl { get; set; } = "https://geocoding.geo.census.gov/geocoder";
    public int TimeoutSeconds { get; set; } = 4;
}
