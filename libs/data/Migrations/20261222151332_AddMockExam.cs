using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Passway.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMockExam : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ExamDurationMinutes",
                table: "ExamNotices",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "MinimumScore",
                table: "ExamNotices",
                type: "numeric(6,2)",
                precision: 6,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "OfficialExamDurationMinutes",
                table: "ExamNotices",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "WrongAnswerPenalty",
                table: "ExamNotices",
                type: "numeric(6,2)",
                precision: 6,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "ExamNoticePart",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ExamNoticeId = table.Column<Guid>(type: "uuid", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    ExamId = table.Column<Guid>(type: "uuid", nullable: false),
                    PointsPerQuestion = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: false),
                    MinimumScore = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamNoticePart", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExamNoticePart_ExamNotices_ExamNoticeId",
                        column: x => x.ExamNoticeId,
                        principalTable: "ExamNotices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ExamNoticePart_Exams_ExamId",
                        column: x => x.ExamId,
                        principalTable: "Exams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MockExams",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExamNoticeId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "text", nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    EndsAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    WrongAnswerPenalty = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MockExams", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MockExams_ExamNotices_ExamNoticeId",
                        column: x => x.ExamNoticeId,
                        principalTable: "ExamNotices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MockExams_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MockExamQuestion",
                columns: table => new
                {
                    MockExamId = table.Column<Guid>(type: "uuid", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    QuestionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Points = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: false),
                    Choice = table.Column<string>(type: "text", nullable: true),
                    ChosenAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MockExamQuestion", x => new { x.MockExamId, x.Position });
                    table.ForeignKey(
                        name: "FK_MockExamQuestion_MockExams_MockExamId",
                        column: x => x.MockExamId,
                        principalTable: "MockExams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MockExamQuestion_Questions_QuestionId",
                        column: x => x.QuestionId,
                        principalTable: "Questions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ExamNoticePart_ExamId",
                table: "ExamNoticePart",
                column: "ExamId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamNoticePart_ExamNoticeId",
                table: "ExamNoticePart",
                column: "ExamNoticeId");

            migrationBuilder.CreateIndex(
                name: "IX_MockExamQuestion_MockExamId_QuestionId",
                table: "MockExamQuestion",
                columns: new[] { "MockExamId", "QuestionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MockExamQuestion_QuestionId",
                table: "MockExamQuestion",
                column: "QuestionId");

            migrationBuilder.CreateIndex(
                name: "IX_MockExams_ExamNoticeId",
                table: "MockExams",
                column: "ExamNoticeId");

            migrationBuilder.CreateIndex(
                name: "IX_MockExams_UserId",
                table: "MockExams",
                column: "UserId",
                unique: true,
                filter: "\"SubmittedAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_MockExams_UserId_StartedAt",
                table: "MockExams",
                columns: new[] { "UserId", "StartedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ExamNoticePart");

            migrationBuilder.DropTable(
                name: "MockExamQuestion");

            migrationBuilder.DropTable(
                name: "MockExams");

            migrationBuilder.DropColumn(
                name: "ExamDurationMinutes",
                table: "ExamNotices");

            migrationBuilder.DropColumn(
                name: "MinimumScore",
                table: "ExamNotices");

            migrationBuilder.DropColumn(
                name: "OfficialExamDurationMinutes",
                table: "ExamNotices");

            migrationBuilder.DropColumn(
                name: "WrongAnswerPenalty",
                table: "ExamNotices");
        }
    }
}
