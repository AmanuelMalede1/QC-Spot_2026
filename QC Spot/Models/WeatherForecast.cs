namespace QC_Spot.Models;

public sealed class WeatherForecast
{
    public Guid HomeGameId { get; init; }
    public string? Summary { get; init; }
    public int? Temperature { get; init; }
    public string? TemperatureUnit { get; init; }
    public string? ShortForecast { get; init; }
    public string? Precipitation { get; init; }
    public string? PrecipitationGuidance { get; init; }
    public DateTimeOffset? ForecastAsOfUtc { get; init; }
    public bool IsRetained { get; init; }
    public bool IsUnavailable { get; init; }
    public bool IsAvailable => !IsUnavailable && (!string.IsNullOrWhiteSpace(Summary) || Temperature.HasValue);
}
