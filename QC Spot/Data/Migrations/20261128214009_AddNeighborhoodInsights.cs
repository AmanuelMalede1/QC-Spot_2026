using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QC_Spot.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddNeighborhoodInsights : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "NeighborhoodInsightRefreshStates",
                columns: table => new
                {
                    Provider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    LastAttemptedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastSuccessfulUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastErrorCategory = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SnapshotUpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NeighborhoodInsightRefreshStates", x => x.Provider);
                });

            migrationBuilder.CreateTable(
                name: "NeighborhoodInsightSnapshots",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Neighborhood = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    BusinessType = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ReportedCrimes = table.Column<int>(type: "int", nullable: false),
                    BuildingPermits = table.Column<int>(type: "int", nullable: false),
                    SafetyScore = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    GrowthScore = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    OverallScore = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    SavedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    SnapshotUpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NeighborhoodInsightSnapshots", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_NeighborhoodInsightSnapshots_Neighborhood",
                table: "NeighborhoodInsightSnapshots",
                column: "Neighborhood");

            migrationBuilder.CreateIndex(
                name: "IX_NeighborhoodInsightSnapshots_OverallScore_Neighborhood",
                table: "NeighborhoodInsightSnapshots",
                columns: new[] { "OverallScore", "Neighborhood" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "NeighborhoodInsightRefreshStates");

            migrationBuilder.DropTable(
                name: "NeighborhoodInsightSnapshots");
        }
    }
}
