using QC_Spot.Models;

namespace QC_Spot.Services;

// Games only. Weather comes from IWeatherForecastProvider (feature 004) so seeded weather
// can never reach the display path (FR-015).
public interface IHomeGameCatalog
{
    IReadOnlyList<HomeGame> GetGames();
}
