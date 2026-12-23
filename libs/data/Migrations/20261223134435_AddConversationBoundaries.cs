using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Passway.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddConversationBoundaries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ArchivedAt",
                table: "TutorTurns",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE "TutorTurns" AS turn
                SET "ArchivedAt" = archived."LastAskedAt"
                FROM (
                    SELECT "Id", max("AskedAt") OVER (
                        PARTITION BY "UserId", ("AskedAt" AT TIME ZONE 'America/Sao_Paulo')::date) AS "LastAskedAt"
                    FROM "TutorTurns"
                    WHERE "IsArchived"
                ) AS archived
                WHERE archived."Id" = turn."Id"
                """);

            migrationBuilder.DropColumn(
                name: "IsArchived",
                table: "TutorTurns");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsArchived",
                table: "TutorTurns",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql(
                """
                UPDATE "TutorTurns" SET "IsArchived" = TRUE WHERE "ArchivedAt" IS NOT NULL
                """);

            migrationBuilder.DropColumn(
                name: "ArchivedAt",
                table: "TutorTurns");
        }
    }
}
