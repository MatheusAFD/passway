using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Passway.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddOwnExamNotices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "OwnerId",
                table: "Topics",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "OwnerId",
                table: "Subjects",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsQuestionCountEstimated",
                table: "ExamNoticeSubject",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "OwnerId",
                table: "ExamNotices",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "RemovedAt",
                table: "ExamNotices",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ExamNoticeAnalyses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamNoticeAnalyses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExamNoticeAnalyses_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ExamNoticeDrafts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Pages = table.Column<string[]>(type: "text[]", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Review = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamNoticeDrafts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExamNoticeDrafts_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TopicSimilarities",
                columns: table => new
                {
                    TopicId = table.Column<Guid>(type: "uuid", nullable: false),
                    KnownTopicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Difference = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TopicSimilarities", x => new { x.TopicId, x.KnownTopicId });
                    table.ForeignKey(
                        name: "FK_TopicSimilarities_Topics_KnownTopicId",
                        column: x => x.KnownTopicId,
                        principalTable: "Topics",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TopicSimilarities_Topics_TopicId",
                        column: x => x.TopicId,
                        principalTable: "Topics",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Topics_OwnerId",
                table: "Topics",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_Subjects_OwnerId",
                table: "Subjects",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamNotices_OwnerId",
                table: "ExamNotices",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamNoticeAnalyses_UserId_StartedAt",
                table: "ExamNoticeAnalyses",
                columns: new[] { "UserId", "StartedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ExamNoticeDrafts_CreatedAt",
                table: "ExamNoticeDrafts",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_ExamNoticeDrafts_UserId",
                table: "ExamNoticeDrafts",
                column: "UserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TopicSimilarities_KnownTopicId",
                table: "TopicSimilarities",
                column: "KnownTopicId");

            migrationBuilder.AddForeignKey(
                name: "FK_ExamNotices_Users_OwnerId",
                table: "ExamNotices",
                column: "OwnerId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Subjects_Users_OwnerId",
                table: "Subjects",
                column: "OwnerId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Topics_Users_OwnerId",
                table: "Topics",
                column: "OwnerId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ExamNotices_Users_OwnerId",
                table: "ExamNotices");

            migrationBuilder.DropForeignKey(
                name: "FK_Subjects_Users_OwnerId",
                table: "Subjects");

            migrationBuilder.DropForeignKey(
                name: "FK_Topics_Users_OwnerId",
                table: "Topics");

            migrationBuilder.DropTable(
                name: "ExamNoticeAnalyses");

            migrationBuilder.DropTable(
                name: "ExamNoticeDrafts");

            migrationBuilder.DropTable(
                name: "TopicSimilarities");

            migrationBuilder.DropIndex(
                name: "IX_Topics_OwnerId",
                table: "Topics");

            migrationBuilder.DropIndex(
                name: "IX_Subjects_OwnerId",
                table: "Subjects");

            migrationBuilder.DropIndex(
                name: "IX_ExamNotices_OwnerId",
                table: "ExamNotices");

            migrationBuilder.DropColumn(
                name: "OwnerId",
                table: "Topics");

            migrationBuilder.DropColumn(
                name: "OwnerId",
                table: "Subjects");

            migrationBuilder.DropColumn(
                name: "IsQuestionCountEstimated",
                table: "ExamNoticeSubject");

            migrationBuilder.DropColumn(
                name: "OwnerId",
                table: "ExamNotices");

            migrationBuilder.DropColumn(
                name: "RemovedAt",
                table: "ExamNotices");
        }
    }
}
