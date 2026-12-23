using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Passway.Data;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class ManyStudyGoalsMigrationTests(TestContext testContext)
{
    private const string PreviousMigration = "AddAiProvider";

    private const string Email = "ana@example.com";

    private const string CompletedSessionId = "0195a000-0000-7000-8000-000000000007";

    private const string PlannedSessionId = "0195a000-0000-7000-8000-000000000008";

    private const string SavedStudy =
        """
        INSERT INTO "Users" ("Id", "Email", "CreatedAt")
        VALUES ('0195a000-0000-7000-8000-000000000001', 'ana@example.com', '2027-02-01T12:00:00Z');

        INSERT INTO "ExamNotices" ("Id", "Slug", "Name", "Organization", "Board", "Year", "ExamDate",
            "ExamDurationMinutes", "WrongAnswerPenalty")
        VALUES ('0195a000-0000-7000-8000-000000000002', 'court', 'Tribunal', 'TJ', 'FGV', 2027, '2027-06-14', 100, 0);

        INSERT INTO "Subjects" ("Id", "Slug", "Name")
        VALUES ('0195a000-0000-7000-8000-000000000003', 'direito', 'Direito Administrativo');

        INSERT INTO "Topics" ("Id", "SubjectId", "Slug", "Name")
        VALUES ('0195a000-0000-7000-8000-000000000004', '0195a000-0000-7000-8000-000000000003', 'atos', 'Atos');

        INSERT INTO "StudyGoals" ("UserId", "ExamNoticeId", "ExamDate", "UpdatedAt")
        VALUES ('0195a000-0000-7000-8000-000000000001', '0195a000-0000-7000-8000-000000000002', '2027-05-02',
            '2027-02-01T12:00:00Z');

        INSERT INTO "StudyAvailabilities" ("Id", "UserId", "DayOfWeek", "StartsAt", "EndsAt")
        VALUES ('0195a000-0000-7000-8000-000000000005', '0195a000-0000-7000-8000-000000000001', 'Friday', '08:00',
            '12:00');

        INSERT INTO "StudyWeeks" ("Id", "UserId", "StartsOn", "ExamNoticeId", "ExamDate", "PlannedAt")
        VALUES ('0195a000-0000-7000-8000-000000000006', '0195a000-0000-7000-8000-000000000001', '2027-03-01',
            '0195a000-0000-7000-8000-000000000002', '2027-05-02', '2027-03-01T11:00:00Z');

        INSERT INTO "StudySessions" ("Id", "StudyWeekId", "Date", "StartsAt", "EndsAt", "Kind", "TopicId",
            "CompletedAt")
        VALUES
            ('0195a000-0000-7000-8000-000000000007', '0195a000-0000-7000-8000-000000000006', '2027-03-01', '19:00',
                '19:50', 'Study', '0195a000-0000-7000-8000-000000000004', '2027-03-01T23:00:00Z'),
            ('0195a000-0000-7000-8000-000000000008', '0195a000-0000-7000-8000-000000000006', '2027-03-03', '19:00',
                '19:50', 'Study', '0195a000-0000-7000-8000-000000000004', NULL);
        """;

    private static readonly DateTimeOffset TuesdayMorning = new(2027, 3, 2, 11, 0, 0, TimeSpan.Zero);

    private string _connectionString = null!;

    private CancellationToken Token => testContext.CancellationToken;

    [TestInitialize]
    public async Task MigrateSavedStudyAsync()
    {
        _connectionString = await PostgresServer.CreateEmptyDatabaseAsync(Token);
        await using var db = CreateContext();
        await db.GetService<IMigrator>().MigrateAsync(PreviousMigration, Token);
        await db.Database.ExecuteSqlRawAsync(SavedStudy, Token);

        await db.Database.MigrateAsync(Token);
    }

    [TestMethod]
    public async Task Migration_SavedGoal_KeepsItsDateWithNormalPriority()
    {
        await using var db = CreateContext();

        var goal = await db.StudyGoals.Include(goal => goal.ExamNotice).SingleAsync(Token);

        Assert.AreEqual("court", goal.ExamNotice.Slug);
        Assert.AreEqual(new DateOnly(2027, 5, 2), goal.ExamDate);
        var priority = await db.Database
            .SqlQuery<string>($"""SELECT "Priority" AS "Value" FROM "StudyGoals" """)
            .SingleAsync(Token);
        Assert.AreEqual("Normal", priority);
    }

    [TestMethod]
    public async Task Migration_SavedWeek_RecordsTheNoticeItWasPlannedWith()
    {
        await using var db = CreateContext();

        var week = await db.StudyWeeks.Include(week => week.ExamNotices).SingleAsync(Token);

        var planned = Assert.ContainsSingle(week.ExamNotices);
        Assert.AreEqual(week.ExamNoticeId, planned.ExamNoticeId);
        Assert.AreEqual(new DateOnly(2027, 5, 2), planned.ExamDate);
        var priority = await db.Database
            .SqlQuery<string>($"""SELECT "Priority" AS "Value" FROM "StudyWeekExamNotices" """)
            .SingleAsync(Token);
        Assert.AreEqual("Normal", priority);
    }

    [TestMethod]
    public async Task Migration_SavedWeek_IsNotPlannedAgain()
    {
        await using var api = new ApiFactory(_connectionString);
        api.Clock.Now = TuesdayMorning;
        var client = await api.CreateSignedInClientAsync(Email, Token);

        var response = await client.PutAsync("/api/study-plan/week", content: null, Token);

        response.EnsureSuccessStatusCode();
        var week = await response.Content.ReadFromJsonAsync<JsonElement>(Token);
        var sessions = week.GetProperty("sessions").EnumerateArray().ToList();
        CollectionAssert.AreEqual(
            new[] { CompletedSessionId, PlannedSessionId },
            sessions.Select(session => session.GetProperty("id").GetString()).ToArray());
        CollectionAssert.AreEqual(
            new[] { true, false },
            sessions.Select(session => session.GetProperty("isCompleted").GetBoolean()).ToArray());
    }

    private AppDbContext CreateContext() => PostgresServer.CreateContext(_connectionString);
}
