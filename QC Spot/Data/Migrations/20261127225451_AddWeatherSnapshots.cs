using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QC_Spot.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddWeatherSnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "GameWeatherSnapshots",
                columns: table => new
                {
                    HomeGameId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ForecastStartUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ForecastEndUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Temperature = table.Column<int>(type: "int", nullable: false),
                    TemperatureUnit = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ProbabilityOfPrecipitation = table.Column<int>(type: "int", nullable: false),
                    ShortForecast = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PrecipitationGuidance = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    LastUpdatedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GameWeatherSnapshots", x => x.HomeGameId);
                });

            migrationBuilder.CreateTable(
                name: "WeatherRefreshStates",
                columns: table => new
                {
                    Provider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    LastAttemptedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastSuccessfulUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastErrorCategory = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeatherRefreshStates", x => x.Provider);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GameWeatherSnapshots_ForecastStartUtc",
                table: "GameWeatherSnapshots",
                column: "ForecastStartUtc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GameWeatherSnapshots");

            migrationBuilder.DropTable(
                name: "WeatherRefreshStates");
        }
    }
}
