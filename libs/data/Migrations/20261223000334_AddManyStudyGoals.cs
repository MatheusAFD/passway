using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Passway.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddManyStudyGoals : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_StudyGoals",
                table: "StudyGoals");

            migrationBuilder.AlterColumn<DateOnly>(
                name: "ExamDate",
                table: "StudyWeeks",
                type: "date",
                nullable: true,
                oldClrType: typeof(DateOnly),
                oldType: "date");

            migrationBuilder.AddColumn<string>(
                name: "Priority",
                table: "StudyGoals",
                type: "text",
                nullable: false,
                defaultValue: "Normal");

            migrationBuilder.AddPrimaryKey(
                name: "PK_StudyGoals",
                table: "StudyGoals",
                columns: new[] { "UserId", "ExamNoticeId" });

            migrationBuilder.CreateTable(
                name: "StudyWeekExamNotices",
                columns: table => new
                {
                    StudyWeekId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExamNoticeId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExamDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Priority = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudyWeekExamNotices", x => new { x.StudyWeekId, x.ExamNoticeId });
                    table.ForeignKey(
                        name: "FK_StudyWeekExamNotices_ExamNotices_ExamNoticeId",
                        column: x => x.ExamNoticeId,
                        principalTable: "ExamNotices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudyWeekExamNotices_StudyWeeks_StudyWeekId",
                        column: x => x.StudyWeekId,
                        principalTable: "StudyWeeks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StudyWeekExamNotices_ExamNoticeId",
                table: "StudyWeekExamNotices",
                column: "ExamNoticeId");

            migrationBuilder.Sql(
                """
                INSERT INTO "StudyWeekExamNotices" ("StudyWeekId", "ExamNoticeId", "ExamDate", "Priority")
                SELECT "Id", "ExamNoticeId", "ExamDate", 'Normal' FROM "StudyWeeks"
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StudyWeekExamNotices");

            migrationBuilder.DropPrimaryKey(
                name: "PK_StudyGoals",
                table: "StudyGoals");

            migrationBuilder.DropColumn(
                name: "Priority",
                table: "StudyGoals");

            migrationBuilder.AlterColumn<DateOnly>(
                name: "ExamDate",
                table: "StudyWeeks",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1),
                oldClrType: typeof(DateOnly),
                oldType: "date",
                oldNullable: true);

            migrationBuilder.AddPrimaryKey(
                name: "PK_StudyGoals",
                table: "StudyGoals",
                column: "UserId");
        }
    }
}
