using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Passway.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddRadar : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RadarContests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    SearchedRegion = table.Column<string>(type: "text", nullable: false),
                    SearchedArea = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Organization = table.Column<string>(type: "text", nullable: false),
                    Region = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    Board = table.Column<string>(type: "text", nullable: true),
                    RegistrationEndsOn = table.Column<DateOnly>(type: "date", nullable: true),
                    Vacancies = table.Column<int>(type: "integer", nullable: true),
                    Salary = table.Column<string>(type: "text", nullable: true),
                    SourceUrl = table.Column<string>(type: "text", nullable: false),
                    Decision = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RadarContests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RadarContests_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RadarSearches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Region = table.Column<string>(type: "text", nullable: false),
                    Area = table.Column<string>(type: "text", nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RadarSearches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RadarSearches_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RadarContests_UserId_SearchedRegion_SearchedArea",
                table: "RadarContests",
                columns: new[] { "UserId", "SearchedRegion", "SearchedArea" });

            migrationBuilder.CreateIndex(
                name: "IX_RadarSearches_UserId_StartedAt",
                table: "RadarSearches",
                columns: new[] { "UserId", "StartedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RadarContests");

            migrationBuilder.DropTable(
                name: "RadarSearches");
        }
    }
}
