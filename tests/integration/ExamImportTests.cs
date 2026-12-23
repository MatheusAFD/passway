using Microsoft.EntityFrameworkCore;
using Passway.Data;
using Passway.Data.Entities;
using Passway.Data.Import;
using Passway.Domain.Exams;
using Passway.Domain.Import;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class ExamImportTests(TestContext testContext)
{
    private static readonly IReadOnlyList<CatalogSubject> Catalog =
        [new("portugues", "Língua Portuguesa", [new("crase", "Crase"), new("sintaxe", "Sintaxe")])];

    private static readonly ExamNoticeFile Notice = new(
        "tj",
        "TJ",
        "Tribunal",
        "FGV",
        2027,
        ExamDate: null,
        new(
            DurationMinutes: 210,
            OfficialDurationMinutes: 270,
            WrongAnswerPenalty: 1m,
            MinimumScore: 40m,
            Parts: []),
        [new("portugues", "Português", Weight: 1m, QuestionCount: 10, [new("Crase", ["crase"])])]);

    private static readonly QuestionFile First = new(
        1,
        QuestionType.TrueFalse,
        Command: "Julgue.",
        Statement: "Primeira.",
        Options: [],
        Answer: "C",
        IsVoided: false,
        Passage: "1",
        Topic: "crase",
        UnusableReason: null);

    private static readonly QuestionFile Second = new(
        2,
        QuestionType.MultipleChoice,
        Command: null,
        Statement: "Segunda.",
        Options: [new("A", "Um"), new("B", "Dois")],
        Answer: "B",
        IsVoided: false,
        Passage: null,
        Topic: "sintaxe",
        UnusableReason: null);

    private string _connectionString = string.Empty;

    private CancellationToken Token => testContext.CancellationToken;

    [TestInitialize]
    public async Task CreateDatabaseAsync() =>
        _connectionString = await PostgresServer.CreateDatabaseAsync(Token);

    [TestMethod]
    public async Task ImportAsync_NewExam_ReturnsSummaryAndStoresTree()
    {
        var summary = await ImportAsync(Exam(First, Second));

        Assert.AreEqual(new ImportSummary(ExamNotices: 1, Topics: 2, Questions: 2), summary);
        var questions = await GetQuestionsAsync();
        Assert.AreEqual("Órgão", questions[0].Exam.Organization);
        Assert.AreEqual("Texto de apoio.", questions[0].Passage?.Text);
        Assert.AreEqual("crase", questions[0].Topic.Slug);
        Assert.AreEqual("C", questions[0].CorrectChoice);
        Assert.IsNull(questions[1].Passage);
        CollectionAssert.AreEqual(
            new[] { "A:Um", "B:Dois" },
            questions[1].Options
                .OrderBy(option => option.Letter)
                .Select(option => $"{option.Letter}:{option.Text}")
                .ToArray());
    }

    [TestMethod]
    public async Task ImportAsync_RunTwice_KeepsSameQuestions()
    {
        await ImportAsync(Exam(First, Second));
        var before = await GetQuestionsAsync();

        await ImportAsync(Exam(First, Second));

        var after = await GetQuestionsAsync();
        CollectionAssert.AreEqual(
            before.Select(question => question.Id).ToArray(),
            after.Select(question => question.Id).ToArray());
        await using var db = CreateContext();
        Assert.AreEqual(1, await db.Exams.CountAsync(Token));
        Assert.AreEqual(1, await db.Set<Passage>().CountAsync(Token));
        Assert.AreEqual(2, await db.Set<QuestionOption>().CountAsync(Token));
    }

    [TestMethod]
    public async Task ImportAsync_CorrectedFile_UpdatesQuestionAndKeepsAnswers()
    {
        await ImportAsync(Exam(First, Second));
        await AnswerAsync(1);

        await ImportAsync(
            Exam(
                First with { Answer = "E", Topic = "sintaxe", Passage = null },
                Second with { Options = [new("A", "Um"), new("C", "Três")], Answer = "C" }) with
            {
                Position = "Analista",
                Passages = [],
            });

        var questions = await GetQuestionsAsync();
        Assert.AreEqual("Analista", questions[0].Exam.Position);
        Assert.AreEqual("E", questions[0].CorrectChoice);
        Assert.AreEqual("sintaxe", questions[0].Topic.Slug);
        Assert.IsNull(questions[0].Passage);
        Assert.HasCount(1, questions[0].Answers);
        CollectionAssert.AreEquivalent(
            new[] { "A", "C" },
            questions[1].Options.Select(option => option.Letter).ToArray());
        await using var db = CreateContext();
        Assert.AreEqual(0, await db.Set<Passage>().CountAsync(Token));
    }

    [TestMethod]
    public async Task ImportAsync_QuestionRemovedWithoutAnswers_DeletesIt()
    {
        await ImportAsync(Exam(First, Second));

        await ImportAsync(Exam(First));

        Assert.AreEqual(1, Assert.ContainsSingle(await GetQuestionsAsync()).Number);
    }

    [TestMethod]
    public async Task ImportAsync_QuestionRemovedWithAnswers_RejectsImport()
    {
        await ImportAsync(Exam(First, Second));
        await AnswerAsync(2);

        var exception = await Assert.ThrowsExactlyAsync<ImportValidationException>(
            () => ImportAsync(Exam(First with { Statement = "Mudou." })));

        Assert.AreEqual(
            "prova: questão 2 já foi respondida e não pode sair do arquivo",
            Assert.ContainsSingle(exception.Errors));
        var questions = await GetQuestionsAsync();
        Assert.HasCount(2, questions);
        Assert.AreEqual("Primeira.", questions[0].Statement);
    }

    [TestMethod]
    public async Task ImportAsync_QuestionRemovedWhileInMockExam_RejectsImport()
    {
        await ImportAsync(Exam(First, Second));
        await AddMockExamAsync(2);

        var exception = await Assert.ThrowsExactlyAsync<ImportValidationException>(() => ImportAsync(Exam(First)));

        Assert.AreEqual(
            "prova: questão 2 está em um simulado e não pode sair do arquivo",
            Assert.ContainsSingle(exception.Errors));
    }

    [TestMethod]
    public async Task ImportAsync_QuestionRemovedWhileInStudySession_RejectsImport()
    {
        await ImportAsync(Exam(First, Second));
        await AddStudySessionAsync(2);

        var exception = await Assert.ThrowsExactlyAsync<ImportValidationException>(() => ImportAsync(Exam(First)));

        Assert.AreEqual(
            "prova: questão 2 está em uma sessão de estudo e não pode sair do arquivo",
            Assert.ContainsSingle(exception.Errors));
    }

    [TestMethod]
    public async Task ImportAsync_ExamWithParts_StoresTheRulesAndReplacesTheParts()
    {
        var rules = Notice.Exam with
        {
            Parts = [new("Básicos", "prova", PointsPerQuestion: 1m, MinimumScore: 10m)],
        };
        var notice = Notice with { Exam = rules };
        await ImportAsync(notice, Exam(First, Second));

        await ImportAsync(notice, Exam(First, Second));

        await using var db = CreateContext();
        var saved = await db.ExamNotices
            .Include(examNotice => examNotice.Parts).ThenInclude(part => part.Exam)
            .SingleAsync(Token);
        var part = Assert.ContainsSingle(saved.Parts);
        Assert.AreEqual((210, 270, 1m, 40m), (
            saved.ExamDurationMinutes,
            saved.OfficialExamDurationMinutes,
            saved.WrongAnswerPenalty,
            saved.MinimumScore));
        Assert.AreEqual((1, "Básicos", "prova", 1m, 10m), (
            part.Position,
            part.Name,
            part.Exam.Slug,
            part.PointsPerQuestion,
            part.MinimumScore));
    }

    [TestMethod]
    public async Task ImportAsync_InvalidQuestion_WritesNothing()
    {
        await Assert.ThrowsExactlyAsync<ImportValidationException>(
            () => ImportAsync(Exam(First with { Topic = "craze" })));

        await using var db = CreateContext();
        Assert.AreEqual(0, await db.ExamNotices.CountAsync(Token));
        Assert.AreEqual(0, await db.Exams.CountAsync(Token));
    }

    [TestMethod]
    public async Task ImportAsync_RepeatedSlug_RejectsImport()
    {
        var exception = await Assert.ThrowsExactlyAsync<ImportValidationException>(
            () => ImportAsync(Exam(First), Exam(First)));

        Assert.AreEqual("prova: aparece em mais de um arquivo", Assert.ContainsSingle(exception.Errors));
    }

    private static ExamFile Exam(params QuestionFile[] questions) => new(
        "prova",
        "Cebraspe",
        "Órgão",
        "Técnico",
        2027,
        "https://example.com/prova.pdf",
        [new("1", "Texto de apoio.")],
        questions);

    private AppDbContext CreateContext() => PostgresServer.CreateContext(_connectionString);

    private Task<ImportSummary> ImportAsync(params ExamFile[] exams) => ImportAsync(Notice, exams);

    private async Task<ImportSummary> ImportAsync(ExamNoticeFile notice, params ExamFile[] exams)
    {
        await using var db = CreateContext();
        return await new ContentImporter(db).ImportAsync(Catalog, [notice], exams, Token);
    }

    private async Task AddMockExamAsync(int number)
    {
        await using var db = CreateContext();
        var user = new User { Email = "ana@example.com", CreatedAt = DateTimeOffset.UtcNow };
        db.Users.Add(user);
        db.MockExams.Add(new MockExam
        {
            UserId = user.Id,
            ExamNoticeId = (await db.ExamNotices.SingleAsync(Token)).Id,
            Kind = MockExamKind.ShortExam,
            StartedAt = DateTimeOffset.UtcNow,
            EndsAt = DateTimeOffset.UtcNow.AddHours(1),
            WrongAnswerPenalty = 1m,
            Questions =
            [
                new()
                {
                    Position = 1,
                    QuestionId = (await db.Questions.SingleAsync(question => question.Number == number, Token)).Id,
                    Points = 1m,
                },
            ],
        });
        await db.SaveChangesAsync(Token);
    }

    private async Task AddStudySessionAsync(int number)
    {
        await using var db = CreateContext();
        var user = new User { Email = "ana@example.com", CreatedAt = DateTimeOffset.UtcNow };
        db.Users.Add(user);
        db.StudyWeeks.Add(new StudyWeek
        {
            UserId = user.Id,
            StartsOn = new DateOnly(2027, 3, 1),
            ExamNoticeId = (await db.ExamNotices.SingleAsync(Token)).Id,
            ExamDate = null,
            Sessions =
            [
                new()
                {
                    Date = new DateOnly(2027, 3, 1),
                    StartsAt = new TimeOnly(19, 0),
                    EndsAt = new TimeOnly(19, 50),
                    Kind = StudySessionKind.Review,
                    Questions =
                    [
                        new()
                        {
                            Position = 1,
                            QuestionId = (await db.Questions.SingleAsync(question => question.Number == number, Token)).Id,
                        },
                    ],
                },
            ],
        });
        await db.SaveChangesAsync(Token);
    }

    private async Task<List<Question>> GetQuestionsAsync()
    {
        await using var db = CreateContext();
        return await db.Questions
            .Include(question => question.Exam)
            .Include(question => question.Passage)
            .Include(question => question.Topic)
            .Include(question => question.Options)
            .Include(question => question.Answers)
            .OrderBy(question => question.Number)
            .ToListAsync(Token);
    }

    private async Task AnswerAsync(int number)
    {
        await using var db = CreateContext();
        var user = new User { Email = "ana@example.com", CreatedAt = DateTimeOffset.UtcNow };
        db.Users.Add(user);
        db.Answers.Add(new Answer
        {
            UserId = user.Id,
            QuestionId = (await db.Questions.SingleAsync(question => question.Number == number, Token)).Id,
            Choice = "C",
            AnsweredAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync(Token);
    }
}
