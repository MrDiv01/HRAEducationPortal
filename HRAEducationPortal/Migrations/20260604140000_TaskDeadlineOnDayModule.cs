using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRAEducationPortal.Migrations
{
    /// <inheritdoc />
    public partial class TaskDeadlineOnDayModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "TaskDeadlineUtc",
                table: "DayModules",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TaskDeadlineUtc",
                table: "DayModules");
        }
    }
}
