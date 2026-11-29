using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QC_Spot.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddScheduleTimeTbd : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsTimeTbd",
                table: "ScheduleSnapshots",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsTimeTbd",
                table: "ScheduleSnapshots");
        }
    }
}
