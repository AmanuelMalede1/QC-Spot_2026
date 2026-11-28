namespace QC_Spot.Models;

public sealed class GameWeatherSnapshot
{
    public Guid HomeGameId { get; set; }
    public DateTimeOffset ForecastStartUtc { get; set; }
    public DateTimeOffset ForecastEndUtc { get; set; }
    public int Temperature { get; set; }
    public string TemperatureUnit { get; set; } = string.Empty;
    public int ProbabilityOfPrecipitation { get; set; }
    public string ShortForecast { get; set; } = string.Empty;
    public string PrecipitationGuidance { get; set; } = string.Empty;
    public DateTimeOffset LastUpdatedUtc { get; set; }
}
