using Microsoft.EntityFrameworkCore;
using Npgsql;
using Passway.Data.Entities;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class SchemaTests(TestContext testContext)
{
    [TestMethod]
    public async Task Topic_DuplicateSlug_IsRejectedByDatabase()
    {
        var ct = testContext.CancellationToken;
        await using var db = PostgresServer.CreateContext(await PostgresServer.CreateDatabaseAsync(ct));
        var subject = new Subject { Slug = "portugues", Name = "Português" };
        db.Topics.AddRange(
            new Topic { Subject = subject, Slug = "crase", Name = "Crase" },
            new Topic { Subject = subject, Slug = "crase", Name = "Crase 2" });

        await Assert.ThrowsExactlyAsync<DbUpdateException>(() => db.SaveChangesAsync(ct));
    }

    [TestMethod]
    public async Task ExamNotice_InUseByStudyGoal_CannotBeDeleted()
    {
        var ct = testContext.CancellationToken;
        await using var db = PostgresServer.CreateContext(await PostgresServer.CreateDatabaseAsync(ct));
        db.StudyGoals.Add(new StudyGoal
        {
            User = new User { Email = "ana@example.com", CreatedAt = DateTimeOffset.UtcNow },
            ExamNotice = CreateExamNotice(),
            UpdatedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync(ct);

        var exception = await Assert.ThrowsExactlyAsync<PostgresException>(
            () => db.ExamNotices.ExecuteDeleteAsync(ct));

        Assert.AreEqual(PostgresErrorCodes.ForeignKeyViolation, exception.SqlState);
    }

    [TestMethod]
    public async Task MockExam_SecondOneOpenForTheSamePerson_IsRejectedByDatabase()
    {
        var ct = testContext.CancellationToken;
        await using var db = PostgresServer.CreateContext(await PostgresServer.CreateDatabaseAsync(ct));
        var user = new User { Email = "ana@example.com", CreatedAt = DateTimeOffset.UtcNow };
        var examNotice = CreateExamNotice();
        db.AddRange(user, examNotice, CreateMockExam(DateTimeOffset.UtcNow), CreateMockExam(null));
        await db.SaveChangesAsync(ct);

        db.Add(CreateMockExam(null));

        var exception = await Assert.ThrowsExactlyAsync<DbUpdateException>(() => db.SaveChangesAsync(ct));
        Assert.AreEqual(
            PostgresErrorCodes.UniqueViolation,
            Assert.IsInstanceOfType<PostgresException>(exception.InnerException).SqlState);

        MockExam CreateMockExam(DateTimeOffset? submittedAt) => new()
        {
            UserId = user.Id,
            ExamNoticeId = examNotice.Id,
            Kind = MockExamKind.ShortExam,
            StartedAt = DateTimeOffset.UtcNow,
            EndsAt = DateTimeOffset.UtcNow,
            SubmittedAt = submittedAt,
            WrongAnswerPenalty = 1m,
        };
    }

    private static ExamNotice CreateExamNotice() => new()
    {
        Slug = "exemplo",
        Name = "Exemplo",
        Organization = "Órgão",
        Board = "Cebraspe",
        Year = 2027,
        ExamDurationMinutes = 210,
        WrongAnswerPenalty = 1m,
    };
}
