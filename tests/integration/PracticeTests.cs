using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Passway.Domain.Exams;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class PracticeTests(TestContext testContext)
{
    private const string NextUrl = "/api/practice/questions/next";

    private static readonly QuestionFile[] NewerQuestions =
    [
        TrueFalse(1, "crase", "N1", "C") with { Passage = "1" },
        TrueFalse(2, "sintaxe", "N2", "E"),
        TrueFalse(3, "crase", "N3 anulada", null) with { IsVoided = true },
        TrueFalse(4, "crase", "N4 com figura", "C") with { UnusableReason = "depende de figura" },
        TrueFalse(5, "atos", "N5", "C") with
        {
            Type = QuestionType.MultipleChoice,
            Options = [new("A", "Um"), new("B", "Dois")],
            Answer = "B",
        },
    ];

    private static readonly ExamFile Newer = new(
        "newer", "Cebraspe", "STM", "Técnico", 2026, "https://example.com/n.pdf", [new("1", "Texto.")], NewerQuestions);

    private static readonly ExamFile Older = new(
        "older", "FGV", "TJ", "Analista", 2024, "https://example.com/o.pdf", [], [TrueFalse(1, "crase", "O1", "C")]);

    private static readonly ExamFile Penal = new(
        "penal", "FGV", "CN", "Agente", 2025, "https://example.com/p.pdf", [], [TrueFalse(1, "crimes", "P1", "C")]);

    private ApiFactory _api = null!;
    private HttpClient _client = null!;

    private CancellationToken Token => testContext.CancellationToken;

    [TestInitialize]
    public async Task StartAsync()
    {
        _api = await ApiFactory.CreateAsync(Token);
        _api.Clock.Now = new DateTimeOffset(2027, 3, 1, 12, 0, 0, TimeSpan.Zero);
        await SampleData.LoadAsync(_api, Token, Older, Newer);
        _client = await SignInAsync("ana@example.com", "court");
    }

    [TestCleanup]
    public async Task StopAsync() => await _api.DisposeAsync();

    [TestMethod]
    [DataRow(NextUrl)]
    [DataRow("/api/practice/progress")]
    public async Task Get_WithoutLogin_Returns401(string url)
    {
        var response = await _api.CreateBrowser().GetAsync(url, Token);

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    [DataRow(NextUrl)]
    [DataRow("/api/practice/progress")]
    public async Task Get_WithoutStudyGoal_Returns409(string url)
    {
        var client = await _api.CreateSignedInClientAsync("bia@example.com", Token);

        var response = await client.GetAsync(url, Token);

        Assert.AreEqual(HttpStatusCode.Conflict, response.StatusCode);
    }

    [TestMethod]
    public async Task Next_FirstQuestion_HasContextAndNoAnswer()
    {
        var json = await _client.GetStringAsync(NextUrl, Token);

        var question = JsonSerializer.Deserialize<JsonElement>(json);
        Assert.AreEqual("N1", question.GetProperty("statement").GetString());
        Assert.AreEqual("Texto.", question.GetProperty("passage").GetString());
        Assert.AreEqual("TrueFalse", question.GetProperty("type").GetString());
        Assert.AreEqual("Cebraspe", question.GetProperty("board").GetString());
        Assert.AreEqual("Língua Portuguesa", question.GetProperty("subjectName").GetString());
        Assert.AreEqual("Crase", question.GetProperty("topicName").GetString());
        Assert.DoesNotContain("correct", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("answer", json, StringComparison.OrdinalIgnoreCase);
    }

    [TestMethod]
    public async Task Next_SkippingToTheEnd_GoesFromNewestExamAndHidesUnavailable()
    {
        CollectionAssert.AreEqual(new[] { "N1", "N2", "N5", "O1" }, await WalkAsync());
    }

    [TestMethod]
    [DataRow("subject=portugues", "N1 N2 O1")]
    [DataRow("topic=crase", "N1 O1")]
    [DataRow("subject=direito", "N5")]
    [DataRow("subject=direito&topic=crase", "")]
    public async Task Next_Filtered_ReturnsOnlyMatches(string filter, string expected)
    {
        Assert.AreEqual(expected, string.Join(' ', await WalkAsync(filter)));
    }

    [TestMethod]
    public async Task Next_ExamNoticeWithoutTopic_HidesItsQuestions()
    {
        var client = await SignInAsync("bia@example.com", "agency");

        CollectionAssert.AreEqual(new[] { "N1", "O1" }, await WalkAsync(client: client));
    }

    [TestMethod]
    public async Task Next_AnsweredQuestion_IsNotNewAnymore()
    {
        await AnswerAsync("N1", "C");

        CollectionAssert.AreEqual(new[] { "N2", "N5", "O1" }, await WalkAsync());
    }

    [TestMethod]
    public async Task Answer_SentAgain_IsStoredOnceAndGetsTheSameReply()
    {
        var key = Guid.NewGuid();

        var first = await AnswerAsync("N1", "E", key: key);
        var second = await AnswerAsync("N1", "E", key: key);

        Assert.AreEqual(HttpStatusCode.OK, second.StatusCode);
        Assert.AreEqual(await first.Content.ReadAsStringAsync(Token), await second.Content.ReadAsStringAsync(Token));
        Assert.AreEqual(1, await CountAnswersAsync());
    }

    [TestMethod]
    public async Task Answer_SentTwiceAtOnce_IsStoredOnce()
    {
        var key = Guid.NewGuid();
        var body = new { questionId = await GetQuestionIdAsync("N1"), choice = "C" };

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ =>
            _client.PostWithKeyAsync(IdempotentRequests.AnswersUrl, body, Token, key)));

        Assert.IsTrue(responses.All(response => response.StatusCode == HttpStatusCode.OK));
        Assert.AreEqual(1, await CountAnswersAsync());
    }

    [TestMethod]
    public async Task Answer_SentAgainAfterLeavingTheExamNotice_GetsTheSameReply()
    {
        var key = Guid.NewGuid();
        await AnswerAsync("N1", "C", key: key);
        (await _client.DeleteAsync("/api/study-goals/court", Token)).EnsureSuccessStatusCode();

        var response = await AnswerAsync("N1", "C", key: key);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [TestMethod]
    [DataRow("N1", "E")]
    [DataRow("O1", "C")]
    public async Task Answer_KeyOfAnotherAnswer_Returns422(string statement, string choice)
    {
        var key = Guid.NewGuid();
        await AnswerAsync("N1", "C", key: key);

        var response = await AnswerAsync(statement, choice, key: key);

        Assert.AreEqual(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.AreEqual(1, await CountAnswersAsync());
    }

    [TestMethod]
    public async Task Answer_KeyOfAnotherPerson_IsStored()
    {
        var bia = await SignInAsync("bia@example.com", "court");
        var key = Guid.NewGuid();
        await AnswerAsync("N1", "C", key: key);

        var response = await AnswerAsync("N1", "E", bia, key);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual(2, await CountAnswersAsync());
    }

    [TestMethod]
    public async Task Answer_WithoutKey_Returns400()
    {
        var questionId = await GetQuestionIdAsync("N1");

        var response = await _client.PostAsJsonAsync(
            IdempotentRequests.AnswersUrl, new { questionId, choice = "C" }, Token);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.AreEqual(0, await CountAnswersAsync());
    }

    [TestMethod]
    public async Task Next_UnknownCursor_Returns404()
    {
        var response = await _client.GetAsync($"{NextUrl}?after={Guid.NewGuid()}", Token);

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public async Task Next_WrongMode_ReturnsOnlyQuestionsWhoseLastAnswerIsWrong()
    {
        await AnswerAsync("N1", "E");
        await AnswerAsync("N2", "C");
        await AnswerAsync("O1", "C");
        await AnswerAsync("N2", "E");

        CollectionAssert.AreEqual(new[] { "N1" }, await WalkAsync("mode=Wrong"));
    }

    [TestMethod]
    public async Task Next_WrongModeMissedAgain_MovesPastIt()
    {
        await AnswerAsync("N1", "E");
        await AnswerAsync("N2", "C");
        var first = await NextAsync("mode=Wrong");
        await AnswerAsync("N1", "E");

        var second = await NextAsync($"mode=Wrong&after={first!.Id}");

        Assert.AreEqual("N2", second?.Statement);
    }

    [TestMethod]
    [DataRow("N1", "C", true, "C")]
    [DataRow("N1", "E", false, "C")]
    [DataRow("N5", "A", false, "B")]
    [DataRow("N5", "B", true, "B")]
    public async Task Answer_ValidChoice_ReturnsResult(
        string statement,
        string choice,
        bool isCorrect,
        string correctChoice)
    {
        var response = await AnswerAsync(statement, choice);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual(
            new Result(isCorrect, correctChoice),
            await response.Content.ReadFromJsonAsync<Result>(Token));
    }

    [TestMethod]
    [DataRow("N1", "A")]
    [DataRow("N1", "")]
    [DataRow("N5", "C")]
    public async Task Answer_InvalidChoice_Returns400AndStoresNothing(string statement, string choice)
    {
        var response = await AnswerAsync(statement, choice);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        await using var db = _api.CreateContext();
        Assert.AreEqual(0, await db.Answers.CountAsync(Token));
    }

    [TestMethod]
    [DataRow("N3 anulada")]
    [DataRow("N4 com figura")]
    public async Task Answer_UnavailableQuestion_Returns404(string statement)
    {
        Assert.AreEqual(HttpStatusCode.NotFound, (await AnswerAsync(statement, "C")).StatusCode);
    }

    [TestMethod]
    public async Task Answer_QuestionOutsideExamNotice_Returns404()
    {
        var client = await SignInAsync("bia@example.com", "agency");

        Assert.AreEqual(HttpStatusCode.NotFound, (await AnswerAsync("N2", "C", client)).StatusCode);
    }

    [TestMethod]
    public async Task Progress_SeveralAnswers_UsesTheLastOfEachQuestion()
    {
        await AnswerAsync("N1", "E");
        await AnswerAsync("N1", "C");
        await AnswerAsync("N2", "C");

        var progress = await GetProgressAsync(_client);

        Assert.AreEqual("Tribunal", progress.ExamNoticeName);
        Assert.AreEqual("4 2 1", $"{progress.Available} {progress.Answered} {progress.Correct}");
        CollectionAssert.AreEqual(
            new[] { "portugues 3 2 1", "direito 1 0 0" },
            progress.Subjects
                .Select(subject => $"{subject.Slug} {subject.Available} {subject.Answered} {subject.Correct}")
                .ToArray());
        CollectionAssert.AreEqual(
            new[] { "crase 2 1 1", "sintaxe 1 1 0" },
            progress.Subjects[0].Topics
                .Select(topic => $"{topic.Slug} {topic.Available} {topic.Answered} {topic.Correct}")
                .ToArray());
    }

    [TestMethod]
    public async Task Progress_AnotherPerson_StartsEmpty()
    {
        await AnswerAsync("N1", "C");
        var client = await SignInAsync("bia@example.com", "court");

        Assert.AreEqual(0, (await GetProgressAsync(client)).Answered);
    }

    [TestMethod]
    public async Task Progress_CorrectedKey_ChangesPastResult()
    {
        await AnswerAsync("N1", "C");

        await SampleData.LoadAsync(
            _api,
            Token,
            Newer with { Questions = [NewerQuestions[0] with { Answer = "E" }, .. NewerQuestions[1..]] });

        var progress = await GetProgressAsync(_client);
        Assert.AreEqual("1 0", $"{progress.Answered} {progress.Correct}");
    }

    [TestMethod]
    [DataRow($"{NextUrl}?examNotice=agency")]
    [DataRow("/api/practice/progress?examNotice=agency")]
    public async Task Get_ExamNoticeNotStudied_Returns404(string url)
    {
        Assert.AreEqual(HttpStatusCode.NotFound, (await _client.GetAsync(url, Token)).StatusCode);
    }

    [TestMethod]
    [DataRow("", "N1 N2 N5 O1")]
    [DataRow("examNotice=court", "N1 N2 N5 O1")]
    [DataRow("examNotice=agency", "N1 O1")]
    public async Task Next_TwoGoals_WalksEachQuestionOnce(string filter, string expected)
    {
        await SaveGoalAsync("agency");

        Assert.AreEqual(expected, string.Join(' ', await WalkAsync(filter)));
    }

    [TestMethod]
    public async Task Next_ExamAlreadyHappened_KeepsItsQuestions()
    {
        var client = await SignInAsync("bia@example.com", "agency");
        await SaveGoalAsync("court", client);
        _api.Clock.Now = new DateTimeOffset(2027, 6, 15, 12, 0, 0, TimeSpan.Zero);
        client = await _api.CreateSignedInClientAsync("bia@example.com", Token);

        CollectionAssert.AreEqual(new[] { "N1", "N2", "N5", "O1" }, await WalkAsync(client: client));
    }

    [TestMethod]
    public async Task Answer_QuestionOfTheSecondGoal_IsAccepted()
    {
        var client = await SignInAsync("bia@example.com", "agency");
        await SaveGoalAsync("court", client);

        Assert.AreEqual(HttpStatusCode.OK, (await AnswerAsync("N1", "C", client)).StatusCode);
        Assert.AreEqual(HttpStatusCode.OK, (await AnswerAsync("N2", "C", client)).StatusCode);
    }

    [TestMethod]
    public async Task Progress_OneGoal_RepeatsTheTotalsUnderItsName()
    {
        await AnswerAsync("N1", "C");

        CollectionAssert.AreEqual(
            new ExamNoticeProgress[] { new("court", "Tribunal", 4, 1, 1) },
            (await GetProgressAsync(_client)).ExamNotices);
    }

    [TestMethod]
    public async Task Progress_TwoGoals_CountsASharedQuestionOnceInTheTotal()
    {
        await SaveGoalAsync("agency");
        await AnswerAsync("N1", "C");
        await AnswerAsync("N2", "C");

        var progress = await GetProgressAsync(_client);

        Assert.AreEqual("Tribunal", progress.ExamNoticeName);
        Assert.AreEqual("4 2 1", $"{progress.Available} {progress.Answered} {progress.Correct}");
        CollectionAssert.AreEqual(
            new ExamNoticeProgress[] { new("court", "Tribunal", 4, 2, 1), new("agency", "Agência", 2, 1, 1) },
            progress.ExamNotices);
    }

    [TestMethod]
    public async Task Progress_FilteredByExamNotice_HasOnlyItsNumbers()
    {
        await SaveGoalAsync("agency");
        await AnswerAsync("N2", "C");

        var progress = await GetProgressAsync(_client, "?examNotice=agency");

        Assert.AreEqual("Agência", progress.ExamNoticeName);
        Assert.AreEqual("2 0 0", $"{progress.Available} {progress.Answered} {progress.Correct}");
        Assert.AreEqual("agency", Assert.ContainsSingle(progress.ExamNotices).Slug);
    }

    [TestMethod]
    [DataRow("", "N1 N2 N5 P1 O1")]
    [DataRow("examNotice=court", "N1 N2 N5 O1")]
    [DataRow("examNotice=agency", "N1 O1")]
    [DataRow("examNotice=council", "N5 P1")]
    [DataRow("examNotice=council&topic=crase", "")]
    [DataRow("topic=atos", "N5")]
    public async Task Next_ThreeGoals_WalksEachQuestionOnce(string filter, string expected)
    {
        await StudyForThreeAsync();

        Assert.AreEqual(expected, string.Join(' ', await WalkAsync(filter)));
    }

    [TestMethod]
    public async Task Next_SharedQuestionMissed_IsWrongInBothNoticesAndOnceInTheUnion()
    {
        await StudyForThreeAsync();
        await AnswerAsync("N5", "A");

        CollectionAssert.AreEqual(new[] { "N5" }, await WalkAsync("mode=Wrong"));
        CollectionAssert.AreEqual(new[] { "N5" }, await WalkAsync("mode=Wrong&examNotice=court"));
        CollectionAssert.AreEqual(new[] { "N5" }, await WalkAsync("mode=Wrong&examNotice=council"));
        Assert.IsEmpty(await WalkAsync("mode=Wrong&examNotice=agency"));
    }

    [TestMethod]
    public async Task Progress_ThreeGoals_CountsSharedQuestionsOnceInTheTotal()
    {
        await StudyForThreeAsync();
        await AnswerAsync("N1", "C");
        await AnswerAsync("N5", "A");
        await AnswerAsync("P1", "C");

        var progress = await GetProgressAsync(_client);

        Assert.AreEqual("5 3 2", $"{progress.Available} {progress.Answered} {progress.Correct}");
        CollectionAssert.AreEqual(
            new ExamNoticeProgress[]
            {
                new("court", "Tribunal", 4, 2, 1),
                new("council", "Conselho", 2, 2, 1),
                new("agency", "Agência", 2, 1, 1),
            },
            progress.ExamNotices);
        CollectionAssert.AreEqual(
            new[] { "portugues", "direito", "penal" },
            progress.Subjects.Select(subject => subject.Slug).ToArray());
    }

    [TestMethod]
    public async Task Progress_ManyGoals_NamesTheNoticesEachTopicServes()
    {
        await StudyForThreeAsync();

        var progress = await GetProgressAsync(_client);

        CollectionAssert.AreEquivalent(
            new[] { "crase: agency court", "sintaxe: court", "atos: council court", "crimes: council" },
            progress.Subjects
                .SelectMany(subject => subject.Topics)
                .Select(topic => $"{topic.Slug}: {string.Join(' ', topic.ExamNoticeSlugs.Order())}")
                .ToArray());
    }

    [TestMethod]
    public async Task Goal_Removed_HidesItsQuestionsButKeepsTheAnswers()
    {
        await StudyForThreeAsync();
        await AnswerAsync("P1", "C");

        (await _client.DeleteAsync("/api/study-goals/council", Token)).EnsureSuccessStatusCode();

        Assert.AreEqual(HttpStatusCode.NotFound, (await AnswerAsync("P1", "C")).StatusCode);
        Assert.AreEqual(
            HttpStatusCode.NotFound,
            (await _client.GetAsync($"{NextUrl}?examNotice=council", Token)).StatusCode);
        Assert.AreEqual(0, (await GetProgressAsync(_client)).Answered);
        await SaveGoalAsync("council");
        Assert.AreEqual(1, (await GetProgressAsync(_client)).Answered);
    }

    [TestMethod]
    public async Task Goal_ExamAlreadyHappened_CanStillBePractised()
    {
        await StudyForThreeAsync();
        _api.Clock.Now = new DateTimeOffset(2027, 6, 15, 12, 0, 0, TimeSpan.Zero);
        _client = await _api.CreateSignedInClientAsync("ana@example.com", Token);

        CollectionAssert.AreEqual(new[] { "N1", "N2", "N5", "O1" }, await WalkAsync("examNotice=court"));
        Assert.AreEqual(HttpStatusCode.OK, (await AnswerAsync("N2", "E")).StatusCode);
        Assert.AreEqual(1, (await GetProgressAsync(_client, "?examNotice=court")).Correct);
    }

    [TestMethod]
    public async Task Goals_OfTwoPeople_DoNotMix()
    {
        await StudyForThreeAsync();
        await AnswerAsync("N1", "C");
        var other = await SignInAsync("bia@example.com", "agency");
        await AnswerAsync("O1", "E", other);

        var progress = await GetProgressAsync(other);

        Assert.AreEqual(
            new ExamNoticeProgress("agency", "Agência", 2, 1, 0),
            Assert.ContainsSingle(progress.ExamNotices));
        CollectionAssert.AreEqual(new[] { "N1" }, await WalkAsync(client: other));
        Assert.AreEqual(HttpStatusCode.NotFound, (await AnswerAsync("P1", "C", other)).StatusCode);
        Assert.AreEqual(
            HttpStatusCode.NotFound,
            (await other.GetAsync($"{NextUrl}?examNotice=council", Token)).StatusCode);
        Assert.AreEqual(1, (await GetProgressAsync(_client)).Answered);
    }

    private static QuestionFile TrueFalse(int number, string topic, string statement, string? answer) =>
        new(
            number,
            QuestionType.TrueFalse,
            Command: "Julgue.",
            statement,
            Options: [],
            answer,
            IsVoided: false,
            Passage: null,
            topic,
            UnusableReason: null);

    private async Task StudyForThreeAsync()
    {
        await SampleData.LoadAsync(
            _api,
            [SampleData.Court, SampleData.Agency, SampleData.Council],
            [Older, Penal, Newer],
            Token);
        await SaveGoalAsync("agency");
        await SaveGoalAsync("council");
    }

    private async Task<HttpClient> SignInAsync(string email, string examNotice)
    {
        var client = await _api.CreateSignedInClientAsync(email, Token);
        var response = await client.PutAsJsonAsync("/api/study-goal", new { examNoticeSlug = examNotice }, Token);
        response.EnsureSuccessStatusCode();
        return client;
    }

    private async Task SaveGoalAsync(string examNotice, HttpClient? client = null)
    {
        var response = await (client ?? _client).PutAsJsonAsync(
            $"/api/study-goals/{examNotice}",
            new { examDate = (DateOnly?)null, priority = "Normal" },
            Token);
        response.EnsureSuccessStatusCode();
    }

    private async Task<Question?> NextAsync(string query, HttpClient? client = null)
    {
        var response = await (client ?? _client).GetAsync($"{NextUrl}?{query}", Token);
        response.EnsureSuccessStatusCode();
        return response.StatusCode == HttpStatusCode.NoContent
            ? null
            : await response.Content.ReadFromJsonAsync<Question>(Token);
    }

    private async Task<string[]> WalkAsync(string filter = "", HttpClient? client = null)
    {
        var statements = new List<string>();
        var question = await NextAsync(filter, client);
        while (question is not null && statements.Count < 10)
        {
            statements.Add(question.Statement);
            question = await NextAsync($"{filter}&after={question.Id}", client);
        }

        return [.. statements];
    }

    private async Task<HttpResponseMessage> AnswerAsync(
        string statement,
        string choice,
        HttpClient? client = null,
        Guid? key = null)
    {
        var questionId = await GetQuestionIdAsync(statement);
        _api.Clock.Now += TimeSpan.FromSeconds(1);
        return await (client ?? _client).PostWithKeyAsync(
            IdempotentRequests.AnswersUrl, new { questionId, choice }, Token, key);
    }

    private async Task<Guid> GetQuestionIdAsync(string statement)
    {
        await using var db = _api.CreateContext();
        return await db.Questions
            .Where(question => question.Statement == statement)
            .Select(question => question.Id)
            .SingleAsync(Token);
    }

    private async Task<int> CountAnswersAsync()
    {
        await using var db = _api.CreateContext();
        return await db.Answers.CountAsync(Token);
    }

    private async Task<Progress> GetProgressAsync(HttpClient client, string filter = "") =>
        (await client.GetFromJsonAsync<Progress>($"/api/practice/progress{filter}", Token))!;

    private sealed record Question(Guid Id, string Statement);

    private sealed record Result(bool IsCorrect, string CorrectChoice);

    private sealed record Topic(string Slug, int Available, int Answered, int Correct, string[] ExamNoticeSlugs);

    private sealed record Subject(string Slug, int Available, int Answered, int Correct, List<Topic> Topics);

    private sealed record ExamNoticeProgress(string Slug, string Name, int Available, int Answered, int Correct);

    private sealed record Progress(
        string ExamNoticeName,
        int Available,
        int Answered,
        int Correct,
        List<Subject> Subjects,
        List<ExamNoticeProgress> ExamNotices);
}
