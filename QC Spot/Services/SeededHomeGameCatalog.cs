using QC_Spot.Models;

namespace QC_Spot.Services;

public sealed class SeededHomeGameCatalog : IHomeGameCatalog, IWeatherForecastProvider
{
    // Fixed IDs so listings saved in the database still point at the same game after the app restarts.
    public static readonly Guid BengalsGameId = new("6f1d2c3a-0b5e-4c2d-9a11-0000000000b1");
    public static readonly Guid RedsGameId = new("6f1d2c3a-0b5e-4c2d-9a11-0000000000a2");
    public static readonly Guid FcCincinnatiGameId = new("6f1d2c3a-0b5e-4c2d-9a11-0000000000c3");

    private readonly IReadOnlyList<HomeGame> _games;
    private readonly IReadOnlyDictionary<Guid, WeatherForecast> _forecasts;

    public SeededHomeGameCatalog()
    {
        var baseDate = DateTimeOffset.Now.Date.AddDays(14);
        var games = new[]
        {
            new HomeGame { Id = BengalsGameId, Team = Team.Bengals, Start = new DateTimeOffset(baseDate.AddHours(13), TimeSpan.FromHours(-4)), Stadium = "Paycor Stadium" },
            new HomeGame { Id = RedsGameId, Team = Team.Reds, Start = new DateTimeOffset(baseDate.AddDays(14).AddHours(18).AddMinutes(40), TimeSpan.FromHours(-4)), Stadium = "Great American Ball Park" },
            new HomeGame { Id = FcCincinnatiGameId, Team = Team.FcCincinnati, Start = new DateTimeOffset(baseDate.AddDays(28).AddHours(19), TimeSpan.FromHours(-4)), Stadium = "TQL Stadium" }
        };
        _games = games;
        _forecasts = games.ToDictionary(game => game.Id, game => new WeatherForecast
        {
            HomeGameId = game.Id,
            Summary = game.Team == Team.Bengals ? "Partly cloudy" : "Clear",
            Temperature = game.Team == Team.Reds ? 76 : 72,
            Precipitation = "10%"
        });
    }

    public IReadOnlyList<HomeGame> GetGames() => _games;

    public WeatherForecast? GetForecast(Guid gameId) => _forecasts.GetValueOrDefault(gameId);
}
