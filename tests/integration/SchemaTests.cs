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
        var cancellationToken = testContext.CancellationToken;
        await using var db = PostgresServer.CreateContext(await PostgresServer.CreateDatabaseAsync(cancellationToken));
        var subject = new Subject { Slug = "portugues", Name = "Português" };
        db.Topics.AddRange(
            new Topic { Subject = subject, Slug = "crase", Name = "Crase" },
            new Topic { Subject = subject, Slug = "crase", Name = "Crase 2" });

        await Assert.ThrowsExactlyAsync<DbUpdateException>(() => db.SaveChangesAsync(cancellationToken));
    }

    [TestMethod]
    public async Task ExamNotice_InUseByStudyGoal_CannotBeDeleted()
    {
        var cancellationToken = testContext.CancellationToken;
        await using var db = PostgresServer.CreateContext(await PostgresServer.CreateDatabaseAsync(cancellationToken));
        db.StudyGoals.Add(new StudyGoal
        {
            User = new User { Email = "ana@example.com", CreatedAt = DateTimeOffset.UtcNow },
            ExamNotice = CreateExamNotice(),
            UpdatedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync(cancellationToken);

        var exception = await Assert.ThrowsExactlyAsync<PostgresException>(
            () => db.ExamNotices.ExecuteDeleteAsync(cancellationToken));

        Assert.AreEqual(PostgresErrorCodes.ForeignKeyViolation, exception.SqlState);
    }

    [TestMethod]
    public async Task MockExam_SecondOneOpenForTheSamePerson_IsRejectedByDatabase()
    {
        var cancellationToken = testContext.CancellationToken;
        await using var db = PostgresServer.CreateContext(await PostgresServer.CreateDatabaseAsync(cancellationToken));
        var user = new User { Email = "ana@example.com", CreatedAt = DateTimeOffset.UtcNow };
        var examNotice = CreateExamNotice();
        db.AddRange(user, examNotice, CreateMockExam(DateTimeOffset.UtcNow), CreateMockExam(submittedAt: null));
        await db.SaveChangesAsync(cancellationToken);

        db.Add(CreateMockExam(submittedAt: null));

        var exception = await Assert.ThrowsExactlyAsync<DbUpdateException>(() => db.SaveChangesAsync(cancellationToken));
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
