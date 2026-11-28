using QC_Spot.Models;

namespace QC_Spot.Services;

internal sealed class EmptyWeatherForecastProvider : IWeatherForecastProvider
{
    public WeatherForecast? GetForecast(Guid gameId) => null;
}
