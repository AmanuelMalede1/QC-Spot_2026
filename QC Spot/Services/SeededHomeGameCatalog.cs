using QC_Spot.Models;

namespace QC_Spot.Services;

public sealed class SeededHomeGameCatalog : IHomeGameCatalog
{
    // Fixed IDs so listings saved in the database still point at the same game after the app restarts.
    // The seeded games carry no weather: seeded forecasts must never be displayed (feature 004, FR-015).
    public static readonly Guid BengalsGameId = new("6f1d2c3a-0b5e-4c2d-9a11-0000000000b1");
    public static readonly Guid RedsGameId = new("6f1d2c3a-0b5e-4c2d-9a11-0000000000a2");
    public static readonly Guid FcCincinnatiGameId = new("6f1d2c3a-0b5e-4c2d-9a11-0000000000c3");

    private readonly IReadOnlyList<HomeGame> _games;

    public SeededHomeGameCatalog()
    {
        var baseDate = DateTimeOffset.Now.Date.AddDays(14);
        _games = new[]
        {
            new HomeGame { Id = BengalsGameId, Team = Team.Bengals, Start = new DateTimeOffset(baseDate.AddHours(13), TimeSpan.FromHours(-4)), Stadium = "Paycor Stadium" },
            new HomeGame { Id = RedsGameId, Team = Team.Reds, Start = new DateTimeOffset(baseDate.AddDays(14).AddHours(18).AddMinutes(40), TimeSpan.FromHours(-4)), Stadium = "Great American Ball Park" },
            new HomeGame { Id = FcCincinnatiGameId, Team = Team.FcCincinnati, Start = new DateTimeOffset(baseDate.AddDays(28).AddHours(19), TimeSpan.FromHours(-4)), Stadium = "TQL Stadium" }
        };
    }

    public IReadOnlyList<HomeGame> GetGames() => _games;
}
