namespace QC_Spot.Models;

public sealed class WeatherForecast
{
    public Guid HomeGameId { get; init; }
    public string? Summary { get; init; }
    public int? Temperature { get; init; }
    public string? Precipitation { get; init; }
    public bool IsAvailable => !string.IsNullOrWhiteSpace(Summary) || Temperature.HasValue;
}
