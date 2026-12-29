using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRAEducationPortal.Migrations
{
    /// <inheritdoc />
    public partial class StudentWeekPlanAccess : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "StudentWeekPlanAccess",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WeekPlanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GrantedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentWeekPlanAccess", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudentWeekPlanAccess_AspNetUsers_StudentId",
                        column: x => x.StudentId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StudentWeekPlanAccess_WeekPlans_WeekPlanId",
                        column: x => x.WeekPlanId,
                        principalTable: "WeekPlans",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_StudentWeekPlanAccess_StudentId_WeekPlanId",
                table: "StudentWeekPlanAccess",
                columns: new[] { "StudentId", "WeekPlanId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudentWeekPlanAccess_WeekPlanId",
                table: "StudentWeekPlanAccess",
                column: "WeekPlanId");

            migrationBuilder.Sql("""
                INSERT INTO [StudentWeekPlanAccess] ([Id], [StudentId], [WeekPlanId], [GrantedAtUtc])
                SELECT NEWID(), ce.[StudentId], wp.[Id], SYSUTCDATETIME()
                FROM [ClassEnrollments] ce
                INNER JOIN [WeekPlans] wp ON wp.[ClassId] = ce.[ClassRoomId]
                WHERE NOT EXISTS (
                    SELECT 1 FROM [StudentWeekPlanAccess] a
                    WHERE a.[StudentId] = ce.[StudentId] AND a.[WeekPlanId] = wp.[Id]);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StudentWeekPlanAccess");
        }
    }
}
