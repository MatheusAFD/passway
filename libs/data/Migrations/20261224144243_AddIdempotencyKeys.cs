using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Passway.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddIdempotencyKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_StudySessions_StudyWeekId",
                table: "StudySessions");

            migrationBuilder.DropIndex(
                name: "IX_ExamNotices_OwnerId",
                table: "ExamNotices");

            migrationBuilder.AddColumn<Guid>(
                name: "IdempotencyKey",
                table: "StudySessions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ReviewId",
                table: "ExamNotices",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "IdempotencyKey",
                table: "Answers",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudySessions_StudyWeekId_IdempotencyKey",
                table: "StudySessions",
                columns: new[] { "StudyWeekId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExamNotices_OwnerId_ReviewId",
                table: "ExamNotices",
                columns: new[] { "OwnerId", "ReviewId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Answers_UserId_IdempotencyKey",
                table: "Answers",
                columns: new[] { "UserId", "IdempotencyKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_StudySessions_StudyWeekId_IdempotencyKey",
                table: "StudySessions");

            migrationBuilder.DropIndex(
                name: "IX_ExamNotices_OwnerId_ReviewId",
                table: "ExamNotices");

            migrationBuilder.DropIndex(
                name: "IX_Answers_UserId_IdempotencyKey",
                table: "Answers");

            migrationBuilder.DropColumn(
                name: "IdempotencyKey",
                table: "StudySessions");

            migrationBuilder.DropColumn(
                name: "ReviewId",
                table: "ExamNotices");

            migrationBuilder.DropColumn(
                name: "IdempotencyKey",
                table: "Answers");

            migrationBuilder.CreateIndex(
                name: "IX_StudySessions_StudyWeekId",
                table: "StudySessions",
                column: "StudyWeekId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamNotices_OwnerId",
                table: "ExamNotices",
                column: "OwnerId");
        }
    }
}
