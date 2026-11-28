using QC_Spot.Models;

namespace QC_Spot.Services;

// The text both card types show for a game's forecast, so they always agree (FR-007).
public static class WeatherDisplay
{
    public static IReadOnlyList<string> Lines(WeatherForecast? forecast)
    {
        if (forecast is null)
            return [WeatherProvider.ForecastCloserMessage];
        if (forecast.IsUnavailable || !forecast.IsAvailable)
            return [WeatherProvider.ForecastUnavailableMessage];

        var lines = new List<string>
        {
            $"{forecast.ShortForecast} · {forecast.Temperature}°{forecast.TemperatureUnit} · {forecast.Precipitation} chance of precipitation"
        };
        if (!string.IsNullOrWhiteSpace(forecast.PrecipitationGuidance))
            lines.Add(forecast.PrecipitationGuidance);
        if (forecast.IsRetained && forecast.ForecastAsOfUtc is DateTimeOffset asOf)
            lines.Add($"Forecast as of {ScheduleTime.FormatEastern(asOf)}");
        return lines;
    }
}

public static class WeatherProvider
{
    public const string Name = "weather.gov";
    public const string Endpoint = "https://api.weather.gov/gridpoints/ILN/35,38/forecast/hourly";
    public const string ForecastUnavailableMessage = "Forecast unavailable";
    public const string ForecastCloserMessage = "Forecast available closer to game day";
    public const string RainGearMessage = "Bring rain gear for the game";
    public const string NoRainMessage = "No rain expected at game time";
}

public sealed class WeatherOptions
{
    public string Endpoint { get; set; } = WeatherProvider.Endpoint;
    public string ApplicationName { get; set; } = "QC Spot";
    // No default: without a real contact (Azure setting Weather__Contact or user secrets)
    // no request is sent to weather.gov (FR-002).
    public string Contact { get; set; } = string.Empty;
    public int TimeoutSeconds { get; set; } = 10;
    public int RefreshMinutes { get; set; } = 60;
    // Pause before the single retry; a Retry-After header from weather.gov wins (capped at 30s).
    public double RetryDelaySeconds { get; set; } = 2;

    public TimeSpan RefreshInterval => TimeSpan.FromMinutes(Math.Max(1, RefreshMinutes));
}

public sealed record HourlyForecastPeriod(
    DateTimeOffset StartUtc,
    DateTimeOffset EndUtc,
    int Temperature,
    string TemperatureUnit,
    int ProbabilityOfPrecipitation,
    string ShortForecast);
