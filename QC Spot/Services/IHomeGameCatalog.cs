using QC_Spot.Models;

namespace QC_Spot.Services;

public interface IHomeGameCatalog
{
    IReadOnlyList<HomeGame> GetGames();
    WeatherForecast? GetForecast(Guid gameId);
}
