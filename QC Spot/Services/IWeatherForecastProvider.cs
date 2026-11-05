using QC_Spot.Models;

namespace QC_Spot.Services;

public interface IWeatherForecastProvider
{
    WeatherForecast? GetForecast(Guid gameId);
}
