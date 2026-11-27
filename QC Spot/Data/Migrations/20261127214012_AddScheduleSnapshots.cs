using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QC_Spot.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddScheduleSnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ProviderRefreshStates",
                columns: table => new
                {
                    Provider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    LastAttemptedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastSuccessfulUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastError = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProviderRefreshStates", x => x.Provider);
                });

            migrationBuilder.CreateTable(
                name: "ScheduleSnapshots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Source = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    SourceGameId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Team = table.Column<int>(type: "int", nullable: false),
                    Opponent = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Start = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Stadium = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsHome = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    LastUpdated = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    IsCanceled = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScheduleSnapshots", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleSnapshots_IsActive_Start",
                table: "ScheduleSnapshots",
                columns: new[] { "IsActive", "Start" });

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleSnapshots_Source_SourceGameId",
                table: "ScheduleSnapshots",
                columns: new[] { "Source", "SourceGameId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProviderRefreshStates");

            migrationBuilder.DropTable(
                name: "ScheduleSnapshots");
        }
    }
}
