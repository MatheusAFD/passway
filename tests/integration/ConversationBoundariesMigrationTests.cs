using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Passway.Data;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class ConversationBoundariesMigrationTests(TestContext testContext)
{
    private const string PreviousMigration = "AddStudySessionQuestions";

    private const string SavedTurns =
        """
        INSERT INTO "Users" ("Id", "Email", "CreatedAt")
        VALUES
            ('0195a000-0000-7000-8000-000000000001', 'ana@example.com', '2027-02-01T12:00:00Z'),
            ('0195a000-0000-7000-8000-000000000002', 'bia@example.com', '2027-02-01T12:00:00Z');

        INSERT INTO "TutorTurns" ("Id", "UserId", "Message", "Reply", "AskedAt", "IsArchived")
        VALUES
            (gen_random_uuid(), '0195a000-0000-7000-8000-000000000001', 'monday morning', 'Ok', '2027-03-01T11:00:00Z', TRUE),
            (gen_random_uuid(), '0195a000-0000-7000-8000-000000000001', 'monday night', 'Ok', '2027-03-02T01:00:00Z', TRUE),
            (gen_random_uuid(), '0195a000-0000-7000-8000-000000000001', 'tuesday', NULL, '2027-03-02T04:00:00Z', TRUE),
            (gen_random_uuid(), '0195a000-0000-7000-8000-000000000001', 'current', 'Ok', '2027-03-02T12:00:00Z', FALSE),
            (gen_random_uuid(), '0195a000-0000-7000-8000-000000000002', 'other person', 'Ok', '2027-03-01T10:00:00Z', TRUE);
        """;

    private string _connectionString = null!;

    private CancellationToken Token => testContext.CancellationToken;

    [TestInitialize]
    public async Task MigrateSavedTurnsAsync()
    {
        _connectionString = await PostgresServer.CreateEmptyDatabaseAsync(Token);
        await using var db = CreateContext();
        await db.GetService<IMigrator>().MigrateAsync(PreviousMigration, Token);
        await db.Database.ExecuteSqlRawAsync(SavedTurns, Token);

        await db.Database.MigrateAsync(Token);
    }

    [TestMethod]
    public async Task Migration_ArchivedTurns_BecomeOneConversationPerPersonAndDay()
    {
        await using var db = CreateContext();

        var turns = await db.Database
            .SqlQuery<string>(
                $"""
                SELECT concat_ws(' ', "Message", to_char("ArchivedAt" AT TIME ZONE 'UTC', 'MM-DD HH24:MI')) AS "Value"
                FROM "TutorTurns"
                """)
            .ToListAsync(Token);

        CollectionAssert.AreEquivalent(
            new[]
            {
                "monday morning 03-02 01:00",
                "monday night 03-02 01:00",
                "tuesday 03-02 04:00",
                "current",
                "other person 03-01 10:00",
            },
            turns);
    }

    [TestMethod]
    public async Task Migration_Undone_KeepsWhatWasArchived()
    {
        await using var db = CreateContext();

        await db.GetService<IMigrator>().MigrateAsync(PreviousMigration, Token);

        var archived = await db.Database
            .SqlQuery<string>($"""SELECT "Message" AS "Value" FROM "TutorTurns" WHERE "IsArchived" """)
            .ToListAsync(Token);
        CollectionAssert.AreEquivalent(
            new[] { "monday morning", "monday night", "tuesday", "other person" },
            archived);
    }

    private AppDbContext CreateContext() => PostgresServer.CreateContext(_connectionString);
}
