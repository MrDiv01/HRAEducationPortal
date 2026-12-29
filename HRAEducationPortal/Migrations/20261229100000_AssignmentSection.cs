using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRAEducationPortal.Migrations
{
    /// <inheritdoc />
    public partial class AssignmentSection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Assignments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WeekPlanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Header = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    PdfPath = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    YouTubeEmbedLink = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DeadlineUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Assignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Assignments_WeekPlans_WeekPlanId",
                        column: x => x.WeekPlanId,
                        principalTable: "WeekPlans",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AssignmentTaskSubmissions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClassId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WeekId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssignmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubmittedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssignmentTaskSubmissions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssignmentTaskSubmissions_AspNetUsers_StudentId",
                        column: x => x.StudentId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AssignmentTaskSubmissions_ClassRooms_ClassId",
                        column: x => x.ClassId,
                        principalTable: "ClassRooms",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AssignmentTaskSubmissions_WeekPlans_WeekId",
                        column: x => x.WeekId,
                        principalTable: "WeekPlans",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AssignmentTaskSubmissions_Assignments_AssignmentId",
                        column: x => x.AssignmentId,
                        principalTable: "Assignments",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AssignmentSubmissionFiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssignmentTaskSubmissionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    FilePath = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssignmentSubmissionFiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssignmentSubmissionFiles_AssignmentTaskSubmissions_AssignmentTaskSubmissionId",
                        column: x => x.AssignmentTaskSubmissionId,
                        principalTable: "AssignmentTaskSubmissions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AssignmentGrades",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssignmentTaskSubmissionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Score = table.Column<int>(type: "int", nullable: false),
                    Feedback = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    GradedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssignmentGrades", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssignmentGrades_AssignmentTaskSubmissions_AssignmentTaskSubmissionId",
                        column: x => x.AssignmentTaskSubmissionId,
                        principalTable: "AssignmentTaskSubmissions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_WeekPlanId",
                table: "Assignments",
                column: "WeekPlanId");

            migrationBuilder.CreateIndex(
                name: "IX_AssignmentTaskSubmissions_StudentId",
                table: "AssignmentTaskSubmissions",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_AssignmentTaskSubmissions_ClassId",
                table: "AssignmentTaskSubmissions",
                column: "ClassId");

            migrationBuilder.CreateIndex(
                name: "IX_AssignmentTaskSubmissions_WeekId",
                table: "AssignmentTaskSubmissions",
                column: "WeekId");

            migrationBuilder.CreateIndex(
                name: "IX_AssignmentTaskSubmissions_AssignmentId",
                table: "AssignmentTaskSubmissions",
                column: "AssignmentId");

            migrationBuilder.CreateIndex(
                name: "IX_AssignmentSubmissionFiles_AssignmentTaskSubmissionId",
                table: "AssignmentSubmissionFiles",
                column: "AssignmentTaskSubmissionId");

            migrationBuilder.CreateIndex(
                name: "IX_AssignmentGrades_AssignmentTaskSubmissionId",
                table: "AssignmentGrades",
                column: "AssignmentTaskSubmissionId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "AssignmentGrades");
            migrationBuilder.DropTable(name: "AssignmentSubmissionFiles");
            migrationBuilder.DropTable(name: "AssignmentTaskSubmissions");
            migrationBuilder.DropTable(name: "Assignments");
        }
    }
}
