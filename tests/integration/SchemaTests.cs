using Microsoft.EntityFrameworkCore;
using Npgsql;
using Passway.Data;
using Passway.Data.Entities;
using Passway.Domain.Exams;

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
    public async Task TutorTurn_PersonDeleted_GoesWithThem()
    {
        var cancellationToken = testContext.CancellationToken;
        await using var db = PostgresServer.CreateContext(await PostgresServer.CreateDatabaseAsync(cancellationToken));
        await AddTutorTurnAsync(db, cancellationToken);

        await db.Users.ExecuteDeleteAsync(cancellationToken);

        Assert.IsFalse(await db.TutorTurns.AnyAsync(cancellationToken));
    }

    [TestMethod]
    public async Task Radar_PersonDeleted_GoesWithThem()
    {
        var cancellationToken = testContext.CancellationToken;
        await using var db = PostgresServer.CreateContext(await PostgresServer.CreateDatabaseAsync(cancellationToken));
        var user = new User { Email = "ana@example.com", CreatedAt = DateTimeOffset.UtcNow };
        db.AddRange(
            user,
            new RadarSearch
            {
                UserId = user.Id,
                Region = ContestRegion.SP,
                Area = ContestArea.Courts,
                StartedAt = DateTimeOffset.UtcNow,
            },
            new RadarContest
            {
                UserId = user.Id,
                SearchedRegion = ContestRegion.SP,
                SearchedArea = ContestArea.Courts,
                Name = "Técnico",
                Organization = "Tribunal Exemplo",
                Region = ContestRegion.SP,
                Status = ContestStatus.Open,
                SourceUrl = "https://example.com/edital",
                Decision = ContestDecision.Interested,
            });
        await db.SaveChangesAsync(cancellationToken);

        await db.Users.ExecuteDeleteAsync(cancellationToken);

        Assert.IsFalse(await db.RadarSearches.AnyAsync(cancellationToken));
        Assert.IsFalse(await db.RadarContests.AnyAsync(cancellationToken));
    }

    [TestMethod]
    public async Task ExamNoticeUpload_PersonDeleted_GoesWithThem()
    {
        var cancellationToken = testContext.CancellationToken;
        await using var db = PostgresServer.CreateContext(await PostgresServer.CreateDatabaseAsync(cancellationToken));
        var user = new User { Email = "ana@example.com", CreatedAt = DateTimeOffset.UtcNow };
        db.AddRange(
            user,
            new ExamNoticeDraft { UserId = user.Id, Pages = ["Página"], CreatedAt = DateTimeOffset.UtcNow },
            new ExamNoticeAnalysis { UserId = user.Id, StartedAt = DateTimeOffset.UtcNow });
        await db.SaveChangesAsync(cancellationToken);

        await db.Users.ExecuteDeleteAsync(cancellationToken);

        Assert.IsFalse(await db.ExamNoticeDrafts.AnyAsync(cancellationToken));
        Assert.IsFalse(await db.ExamNoticeAnalyses.AnyAsync(cancellationToken));
    }

    [TestMethod]
    public async Task Question_WithTutorTurns_CannotBeDeleted()
    {
        var cancellationToken = testContext.CancellationToken;
        await using var db = PostgresServer.CreateContext(await PostgresServer.CreateDatabaseAsync(cancellationToken));
        await AddTutorTurnAsync(db, cancellationToken);

        var exception = await Assert.ThrowsExactlyAsync<PostgresException>(
            () => db.Questions.ExecuteDeleteAsync(cancellationToken));

        Assert.AreEqual(PostgresErrorCodes.ForeignKeyViolation, exception.SqlState);
    }

    [TestMethod]
    public async Task TutorTurn_WithoutQuestion_KeepsItsSourcesByName()
    {
        var cancellationToken = testContext.CancellationToken;
        await using var db = PostgresServer.CreateContext(await PostgresServer.CreateDatabaseAsync(cancellationToken));
        var user = new User { Email = "ana@example.com", CreatedAt = DateTimeOffset.UtcNow };
        db.Users.Add(user);
        db.TutorTurns.Add(new TutorTurn
        {
            UserId = user.Id,
            Message = "Onde estou pior?",
            AskedAt = DateTimeOffset.UtcNow,
            Sources = [TutorSource.Progress, TutorSource.MockExams],
        });
        await db.SaveChangesAsync(cancellationToken);

        var names = await db.Database
            .SqlQuery<string>($"""SELECT unnest("Sources") AS "Value" FROM "TutorTurns" """)
            .ToListAsync(cancellationToken);

        CollectionAssert.AreEqual(new[] { "Progress", "MockExams" }, names);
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

    private static async Task AddTutorTurnAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        var user = new User { Email = "ana@example.com", CreatedAt = DateTimeOffset.UtcNow };
        var question = new Question
        {
            Number = 1,
            Type = QuestionType.TrueFalse,
            Statement = "Enunciado",
            CorrectChoice = "C",
            Topic = new Topic
            {
                Subject = new Subject { Slug = "portugues", Name = "Português" },
                Slug = "crase",
                Name = "Crase",
            },
        };
        db.Exams.Add(new Exam
        {
            Slug = "exam",
            Board = "Cebraspe",
            Organization = "STM",
            Position = "Técnico",
            Year = 2026,
            SourceUrl = "https://example.com/exam.pdf",
            Questions = [question],
        });
        db.Users.Add(user);
        db.TutorTurns.Add(new TutorTurn
        {
            UserId = user.Id,
            QuestionId = question.Id,
            Message = "Por que errei?",
            AskedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync(cancellationToken);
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
