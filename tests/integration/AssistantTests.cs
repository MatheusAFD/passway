using System.Net;
using System.Net.Http.Json;
using System.Net.ServerSentEvents;
using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Passway.Api.Tutor;
using Passway.Data.Entities;
using Passway.Domain.Exams;
using Passway.Domain.Import;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class AssistantTests(TestContext testContext)
{
    private const string Url = "/api/assistant/turns";

    private const string Email = "ana@example.com";

    private const string Message = "Onde estou pior?";

    private const string FullReply = "O item troca a regra pela exceção.";

    private static readonly DateOnly Monday = new(2027, 3, 1);

    private static readonly ExamNoticeFile Court = SampleData.Court with
    {
        Exam = SampleData.Court.Exam with { MinimumScore = 50m, WrongAnswerPenalty = 0.5m },
    };

    private static readonly ExamFile Exam = new(
        "exam",
        "FGV",
        "STM",
        "Técnico",
        2026,
        "https://example.com/e.pdf",
        [new("1", "Texto de apoio.")],
        [
            CreateQuestion(1, "crase", "Crase um") with { Passage = "1", Command = "Julgue o item." },
            CreateQuestion(2, "crase", "Crase dois"),
            CreateQuestion(3, "crase", "Crase três"),
            CreateQuestion(4, "crase", "Crase quatro"),
            CreateQuestion(5, "crase", "Crase cinco"),
            CreateQuestion(6, "atos", "Atos um") with
            {
                Type = QuestionType.MultipleChoice,
                Options = [new("A", "Primeira"), new("B", "Segunda")],
                Answer = "B",
            },
            CreateQuestion(7, "atos", "Atos dois"),
        ]);

    private ApiFactory _api = null!;
    private HttpClient _client = null!;

    private CancellationToken Token => testContext.CancellationToken;

    [TestInitialize]
    public async Task StartAsync()
    {
        _api = await ApiFactory.CreateAsync(Token);
        MoveTo(Monday, 8);
        await SampleData.LoadAsync(_api, [Court, SampleData.Agency], [Exam], Token);
        _client = await SignInAsync(Email);
    }

    [TestCleanup]
    public async Task StopAsync() => await _api.DisposeAsync();

    [TestMethod]
    public async Task Ask_StreamsTheSourcesAndTheReplyAndKeepsBoth()
    {
        _api.Tutor.ToolCalls = [new("get_progress"), new("get_exam_notice"), new("get_progress")];

        var events = await AskAsync();

        CollectionAssert.AreEqual(
            new[] { "source", "source", "delta", "delta", "done" },
            events.Select(item => item.Type).ToArray());
        CollectionAssert.AreEqual(
            new[] { "Progress", "ExamNotice" },
            events.Select(item => item.Source).OfType<string>().ToArray());
        var turn = Assert.ContainsSingle(await GetTurnsAsync());
        Assert.AreEqual(events[^1].TurnId, turn.Id);
        Assert.AreEqual(Message, turn.Message);
        Assert.AreEqual(FullReply, turn.Reply);
        CollectionAssert.AreEqual(new[] { "Progress", "ExamNotice" }, turn.Sources);
    }

    [TestMethod]
    public async Task Ask_Again_CarriesTheConversationAndTheTools()
    {
        await AskAsync();
        _api.Clock.Now += TimeSpan.FromSeconds(1);

        await AskAsync("E depois?");

        var prompt = _api.Tutor.Prompts.Last();
        Assert.AreEqual(new TutorExchange(Message, FullReply), Assert.ContainsSingle(prompt.History));
        CollectionAssert.AreEqual(
            new[] { "get_exam_notice", "get_progress", "get_study_week", "get_answered_questions", "get_mock_exams" },
            prompt.Tools.Select(tool => tool.Name).ToArray());
    }

    [TestMethod]
    public async Task Clear_StartsANewConversationButKeepsCountingTowardsTheLimit()
    {
        for (var number = 1; number <= 10; number++)
        {
            await AskAsync();
        }

        var response = await _client.DeleteAsync(Url, Token);

        Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode);
        Assert.IsEmpty(await GetTurnsAsync());
        Assert.AreEqual(HttpStatusCode.TooManyRequests, (await PostAsync(Message)).StatusCode);
        _api.Clock.Now += TimeSpan.FromMinutes(1);
        await AskAsync();
        Assert.IsEmpty(_api.Tutor.Prompts.Last().History);
        Assert.HasCount(1, await GetTurnsAsync());
    }

    [TestMethod]
    public async Task Clear_LeavesOtherPeopleAndTheQuestionConversationsAlone()
    {
        var other = await SignInAsync("bia@example.com");
        await AskAsync(client: other);
        var tutorUrl = $"/api/practice/questions/{await AnswerAsync("Crase um", "E")}/tutor-turns";
        await ReadEventsAsync(await PostAsync(Message, url: tutorUrl));

        await _client.DeleteAsync(Url, Token);

        Assert.HasCount(1, await GetTurnsAsync(other));
        Assert.HasCount(1, (await _client.GetFromJsonAsync<List<Turn>>(tutorUrl, Token))!);
    }

    [TestMethod]
    public async Task Turns_OfTheQuestionTutorOrAnotherPerson_AreNotShownNorSent()
    {
        await AskAsync(client: await SignInAsync("bia@example.com"));
        var tutorUrl = $"/api/practice/questions/{await AnswerAsync("Crase um", "E")}/tutor-turns";
        await ReadEventsAsync(await PostAsync(Message, url: tutorUrl));

        Assert.IsEmpty(await GetTurnsAsync());
        await AskAsync();
        Assert.IsEmpty(_api.Tutor.Prompts.Last().History);
        Assert.HasCount(1, (await _client.GetFromJsonAsync<List<Turn>>(tutorUrl, Token))!);
    }

    [TestMethod]
    public async Task Ask_LimitUsedUpInTheQuestionTutor_Returns429()
    {
        var tutorUrl = $"/api/practice/questions/{await AnswerAsync("Crase um", "E")}/tutor-turns";
        for (var number = 1; number <= 10; number++)
        {
            await ReadEventsAsync(await PostAsync(Message, url: tutorUrl));
        }

        Assert.AreEqual(HttpStatusCode.TooManyRequests, (await PostAsync(Message)).StatusCode);
    }

    [TestMethod]
    public async Task Ask_WithoutExamNotice_Returns409()
    {
        var client = await _api.CreateSignedInClientAsync("bia@example.com", Token);

        var response = await PostAsync(Message, client);

        Assert.AreEqual(HttpStatusCode.Conflict, response.StatusCode);
        Assert.AreEqual("Escolha um edital antes de tirar dúvidas.", await ReadDetailAsync(response));
        Assert.IsEmpty(_api.Tutor.Prompts);
    }

    [TestMethod]
    public async Task Ask_DuringAMockExam_Returns409UntilItEnds()
    {
        var id = await StartMockExamAsync();

        var response = await PostAsync(Message);

        Assert.AreEqual(HttpStatusCode.Conflict, response.StatusCode);
        Assert.AreEqual("Termine o simulado antes de falar com o assistente.", await ReadDetailAsync(response));
        Assert.IsEmpty(_api.Tutor.Prompts);
        await SubmitMockExamAsync(id);
        await AskAsync();
    }

    [TestMethod]
    public async Task Ask_MockExamOutOfTime_IsAccepted()
    {
        await StartMockExamAsync();
        _api.Clock.Now += TimeSpan.FromDays(1);

        await AskAsync();
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("  ")]
    [DataRow("\u0000")]
    public async Task Ask_InvalidMessage_Returns400(string message)
    {
        Assert.AreEqual(HttpStatusCode.BadRequest, (await PostAsync(message)).StatusCode);
    }

    [TestMethod]
    public async Task Ask_AToolFails_SaysSoWithoutLoggingAnythingPrivate()
    {
        var logs = new RecordingLoggerProvider();
        await using var api = _api.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Trace).AddProvider(logs))));
        var client = api.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        var token = await _api.RequestTokenAsync(client, Email, Token);
        await client.PostAsJsonAsync("/api/auth/magic-link/verify", new { token }, Token);
        _api.Tutor.ToolCalls = [new("get_progress", new { topic = "assunto sigiloso" })];
        _api.Tutor.Failure = new HttpRequestException("segredo do provedor");

        var events = await ReadEventsAsync(await PostAsync("pergunta sigilosa", client));

        Assert.AreEqual("failed", events[^1].Type);
        Assert.IsEmpty(await GetTurnsAsync());
        var written = string.Join('\n', logs.Lines);
        Assert.Contains(nameof(HttpRequestException), written);
        foreach (var secret in new[] { "segredo do provedor", "pergunta sigilosa", "assunto sigiloso" })
        {
            Assert.DoesNotContain(secret, written);
        }
    }

    [TestMethod]
    public async Task Ask_DoesNotTellTheAssistantWhoIsAsking()
    {
        await AnswerAsync("Crase um", "E");
        await PlanWeekAsync();
        await SubmitMockExamAsync(await StartMockExamAsync());

        var results = string.Concat(await RunEveryToolAsync());

        await using var db = _api.CreateContext();
        var userId = await db.Users.Select(user => user.Id).SingleAsync(Token);
        var prompt = _api.Tutor.Prompts.Last();
        var sent = $"{prompt.Instructions}{prompt.QuestionContext}{prompt.Message}{results}";
        Assert.DoesNotContain(Email, sent);
        Assert.DoesNotContain($"{userId}", sent);
    }

    [TestMethod]
    public async Task Tools_PersonJustStarted_SayThereIsNothingYet()
    {
        var results = await RunEveryToolAsync();

        Assert.AreEqual(0, Parse(results[1]).GetProperty("answered").GetInt32());
        Assert.IsFalse(Parse(results[1]).TryGetProperty("accuracyPercent", out _));
        Assert.Contains("Não há sessões montadas para esta semana.", results[2]);
        Assert.AreEqual(0, Parse(results[3]).GetProperty("total").GetInt32());
        Assert.Contains("A pessoa ainda não entregou nenhum simulado.", results[4]);
    }

    [TestMethod]
    public async Task Tools_OnlyRead()
    {
        await AnswerAsync("Crase um", "E");
        await PlanWeekAsync();
        MoveTo(Monday.AddDays(3), 8);
        var before = await CountRowsAsync();

        await RunEveryToolAsync();

        Assert.AreEqual(before with { Turns = before.Turns + 1 }, await CountRowsAsync());
    }

    [TestMethod]
    public async Task ExamNotice_HasTheDateTheDaysLeftAndTheWeightOfEachSubject()
    {
        var notice = await RunAsync("get_exam_notice");

        Assert.AreEqual("Tribunal", notice.GetProperty("name").GetString());
        Assert.AreEqual("2027-06-14", notice.GetProperty("examDate").GetString());
        Assert.AreEqual(105, notice.GetProperty("daysLeft").GetInt32());
        var subjects = notice.GetProperty("subjects");
        Assert.AreEqual(25m, subjects[0].GetProperty("examSharePercent").GetDecimal());
        Assert.AreEqual(75m, subjects[1].GetProperty("examSharePercent").GetDecimal());
    }

    [TestMethod]
    public async Task ExamNotice_PersonChoseAnotherDate_UsesIt()
    {
        await ChooseAsync(_client, "court", Monday.AddDays(10));

        Assert.AreEqual(10, (await RunAsync("get_exam_notice")).GetProperty("daysLeft").GetInt32());
    }

    [TestMethod]
    public async Task ExamNotice_WithoutDate_SaysNothingAboutIt()
    {
        await ChooseAsync(_client, "agency");

        Assert.IsFalse((await RunAsync("get_exam_notice")).TryGetProperty("daysLeft", out _));
    }

    [TestMethod]
    public async Task Progress_WithoutTopic_HasTheTotalsAndTheWeakestTopicsFirst()
    {
        await AnswerAsync("Crase um", "C");
        await AnswerAsync("Crase dois", "C");
        await AnswerAsync("Crase três", "E");
        await AnswerAsync("Atos um", "A");

        var progress = await RunAsync("get_progress");

        Assert.AreEqual(7, progress.GetProperty("available").GetInt32());
        Assert.AreEqual(4, progress.GetProperty("answered").GetInt32());
        Assert.AreEqual(50, progress.GetProperty("accuracyPercent").GetInt32());
        Assert.AreEqual(67, progress.GetProperty("subjects")[0].GetProperty("accuracyPercent").GetInt32());
        CollectionAssert.AreEqual(
            new[] { "Atos administrativos", "Crase" },
            progress.GetProperty("weakestTopics").EnumerateArray()
                .Select(topic => topic.GetProperty("name").GetString())
                .ToArray());
        Assert.AreEqual(0, progress.GetProperty("topicsNotStarted").GetInt32());
    }

    [TestMethod]
    [DataRow("CRASE", "Crase")]
    [DataRow("questões de crase", "Crase")]
    [DataRow("lingua portuguesa", "Crase,Sintaxe")]
    [DataRow("Língua Portuguesa", "Crase,Sintaxe")]
    public async Task Progress_WithTopic_FindsItHoweverItIsWritten(string topic, string expected)
    {
        var progress = await RunAsync("get_progress", new { topic });

        Assert.AreEqual(
            expected,
            string.Join(',', progress.GetProperty("topics").EnumerateArray()
                .Select(item => item.GetProperty("name").GetString())));
    }

    [TestMethod]
    [DataRow("get_progress")]
    [DataRow("get_answered_questions")]
    public async Task Tool_TopicOutsideTheExamNotice_ListsTheSubjectsThatExist(string tool)
    {
        var result = await RunAsync(tool, new { topic = "astronomia" });

        Assert.AreEqual("Esse assunto não está no edital escolhido.", result.GetProperty("message").GetString());
        Assert.AreEqual("Língua Portuguesa", result.GetProperty("subjects")[0].GetString());
    }

    [TestMethod]
    public async Task Tool_InputOfTheWrongType_IsIgnored()
    {
        await AnswerAsync("Crase um", "E");

        var result = await RunAsync("get_answered_questions", new { topic = 5, only_wrong = "sim", skip = -3 });

        Assert.AreEqual(1, result.GetProperty("total").GetInt32());
        Assert.AreEqual(1, result.GetProperty("questions").GetArrayLength());
    }

    [TestMethod]
    public async Task Questions_OnlyAnsweredOnesAppear()
    {
        await AnswerAsync("Crase um", "E");
        await AnswerAsync("Crase dois", "C");
        await AnswerAsync("Crase três", "E", await SignInAsync("bia@example.com"));

        var wrong = await RunAsync("get_answered_questions");
        var all = await RunAsync("get_answered_questions", new { only_wrong = false });

        CollectionAssert.AreEqual(new[] { "Crase um" }, GetStatements(wrong));
        CollectionAssert.AreEquivalent(new[] { "Crase um", "Crase dois" }, GetStatements(all));
    }

    [TestMethod]
    public async Task Questions_HaveEverythingNeededToExplainThem()
    {
        await AnswerAsync("Crase um", "E");
        _api.Clock.Now += TimeSpan.FromMinutes(1);
        await AnswerAsync("Atos um", "A");

        var questions = (await RunAsync("get_answered_questions")).GetProperty("questions");

        Assert.AreEqual("Atos um", questions[0].GetProperty("statement").GetString());
        Assert.AreEqual("Segunda", questions[0].GetProperty("options")[1].GetProperty("text").GetString());
        Assert.AreEqual("B", questions[0].GetProperty("correctChoice").GetString());
        Assert.AreEqual("A", questions[0].GetProperty("personChoice").GetString());
        Assert.AreEqual("Texto de apoio.", questions[1].GetProperty("passage").GetString());
        Assert.AreEqual("Julgue o item.", questions[1].GetProperty("command").GetString());
    }

    [TestMethod]
    public async Task Questions_MoreThanThree_ComeInParts()
    {
        foreach (var statement in new[] { "Crase um", "Crase dois", "Crase três", "Crase quatro", "Atos dois" })
        {
            await AnswerAsync(statement, "E");
            _api.Clock.Now += TimeSpan.FromMinutes(1);
        }

        var first = await RunAsync("get_answered_questions", new { topic = "crase" });
        var next = await RunAsync("get_answered_questions", new { topic = "crase", skip = 3 });

        Assert.AreEqual(4, first.GetProperty("total").GetInt32());
        CollectionAssert.AreEqual(new[] { "Crase quatro", "Crase três", "Crase dois" }, GetStatements(first));
        CollectionAssert.AreEqual(new[] { "Crase um" }, GetStatements(next));
    }

    [TestMethod]
    public async Task StudyWeek_ShowsWhatWasDoneMissedAndIsStillToCome()
    {
        await PlanWeekAsync();
        MoveTo(Monday.AddDays(2), 8);

        var week = await RunAsync("get_study_week");

        Assert.AreEqual("2027-03-03", week.GetProperty("today").GetString());
        Assert.AreEqual("Wednesday", week.GetProperty("todayIs").GetString());
        var sessions = week.GetProperty("sessions").EnumerateArray().ToList();
        Assert.AreEqual("done", sessions[0].GetProperty("status").GetString());
        Assert.AreEqual("missed", sessions[1].GetProperty("status").GetString());
        Assert.AreEqual("pending", sessions[^1].GetProperty("status").GetString());
        Assert.AreEqual("2027-03-03", sessions[^1].GetProperty("date").GetString());
    }

    [TestMethod]
    public async Task StudyWeek_OfAnotherExamNotice_IsNotShown()
    {
        await PlanWeekAsync();
        await ChooseAsync(_client, "agency", Monday.AddDays(60));

        Assert.IsTrue((await RunAsync("get_study_week")).TryGetProperty("message", out _));
    }

    [TestMethod]
    public async Task MockExams_HaveTheScoreAndTheSubjectsOfTheLatest()
    {
        await SubmitMockExamAsync(await StartMockExamAsync());

        var result = await RunAsync("get_mock_exams");

        Assert.AreEqual(1, result.GetProperty("total").GetInt32());
        var mockExam = result.GetProperty("mockExams")[0];
        Assert.AreEqual("2027-03-01", mockExam.GetProperty("date").GetString());
        Assert.AreEqual(0, mockExam.GetProperty("scorePercent").GetInt32());
        Assert.AreEqual(
            mockExam.GetProperty("questionCount").GetInt32(),
            result.GetProperty("latest").GetProperty("blank").GetInt32());
        Assert.AreEqual(2, result.GetProperty("latest").GetProperty("subjects").GetArrayLength());
    }

    private static QuestionFile CreateQuestion(int number, string topic, string statement) => new(
        number,
        QuestionType.TrueFalse,
        Command: null,
        statement,
        Options: [],
        Answer: "C",
        IsVoided: false,
        Passage: null,
        topic,
        UnusableReason: null);

    private static JsonElement Parse(string json) => JsonSerializer.Deserialize<JsonElement>(json);

    private static string?[] GetStatements(JsonElement result) =>
    [
        .. result.GetProperty("questions").EnumerateArray()
            .Select(question => question.GetProperty("statement").GetString()),
    ];

    private void MoveTo(DateOnly date, int hour) =>
        _api.Clock.Now = new DateTimeOffset(date, new TimeOnly(hour, 0), TimeSpan.FromHours(-3)).ToUniversalTime();

    private async Task<HttpClient> SignInAsync(string email)
    {
        var client = await _api.CreateSignedInClientAsync(email, Token);
        await ChooseAsync(client, "court");
        return client;
    }

    private async Task ChooseAsync(HttpClient client, string examNoticeSlug, DateOnly? examDate = null)
    {
        var response = await client.PutAsJsonAsync("/api/study-goal", new { examNoticeSlug, examDate }, Token);
        response.EnsureSuccessStatusCode();
    }

    private async Task<Guid> AnswerAsync(string statement, string choice, HttpClient? client = null)
    {
        await using var db = _api.CreateContext();
        var questionId = await db.Questions
            .Where(question => question.Statement == statement)
            .Select(question => question.Id)
            .SingleAsync(Token);
        var response = await (client ?? _client).PostAsJsonAsync(
            "/api/practice/answers",
            new { questionId, choice },
            Token);
        response.EnsureSuccessStatusCode();
        return questionId;
    }

    private async Task PlanWeekAsync()
    {
        var routine = await _client.PutAsJsonAsync(
            "/api/study-plan/routine",
            new
            {
                availability = new[]
                {
                    new { dayOfWeek = "Monday", startsAt = "19:00:00", endsAt = "19:50:00" },
                    new { dayOfWeek = "Tuesday", startsAt = "19:00:00", endsAt = "19:50:00" },
                    new { dayOfWeek = "Wednesday", startsAt = "19:00:00", endsAt = "19:50:00" },
                },
                restrictions = Array.Empty<object>(),
            },
            Token);
        routine.EnsureSuccessStatusCode();
        var response = await _client.PutAsync("/api/study-plan/week", content: null, Token);
        response.EnsureSuccessStatusCode();
        var week = await response.Content.ReadFromJsonAsync<JsonElement>(Token);
        var sessionId = week.GetProperty("sessions")[0].GetProperty("id").GetGuid();
        var completion = await _client.PutAsync(
            $"/api/study-plan/sessions/{sessionId}/completion",
            content: null,
            Token);
        completion.EnsureSuccessStatusCode();
    }

    private async Task<Guid> StartMockExamAsync()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/mock-exams",
            new { kind = "ShortExam", questionCount = 7 },
            Token);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>(Token)).GetProperty("id").GetGuid();
    }

    private async Task SubmitMockExamAsync(Guid id) =>
        (await _client.PutAsync($"/api/mock-exams/{id}/submission", content: null, Token)).EnsureSuccessStatusCode();

    private async Task<JsonElement> RunAsync(string tool, object? input = null)
    {
        _api.Tutor.ToolCalls = [new(tool, input)];
        await AskAsync();
        return Parse(_api.Tutor.ToolResults[^1]);
    }

    private async Task<IReadOnlyList<string>> RunEveryToolAsync()
    {
        _api.Tutor.ToolCalls =
        [
            new("get_exam_notice"),
            new("get_progress"),
            new("get_study_week"),
            new("get_answered_questions"),
            new("get_mock_exams"),
        ];
        await AskAsync();
        return _api.Tutor.ToolResults;
    }

    private async Task<Rows> CountRowsAsync()
    {
        await using var db = _api.CreateContext();
        return new(
            await db.TutorTurns.CountAsync(Token),
            await db.Answers.CountAsync(Token),
            await db.StudyWeeks.CountAsync(Token),
            string.Join(',', await db.StudySessions
                .OrderBy(session => session.Id)
                .Select(session => session.Id)
                .ToListAsync(Token)),
            await db.MockExams.CountAsync(Token));
    }

    private Task<HttpResponseMessage> PostAsync(string message, HttpClient? client = null, string url = Url) =>
        (client ?? _client).PostAsJsonAsync(url, new { message }, Token);

    private async Task<List<Event>> AskAsync(string message = Message, HttpClient? client = null)
    {
        var events = await ReadEventsAsync(await PostAsync(message, client));
        Assert.AreEqual("done", events[^1].Type);
        return events;
    }

    private async Task<List<Event>> ReadEventsAsync(HttpResponseMessage response)
    {
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var events = new List<Event>();
        await using var stream = await response.Content.ReadAsStreamAsync(Token);
        await foreach (var item in SseParser.Create(stream).EnumerateAsync(Token))
        {
            events.Add(JsonSerializer.Deserialize<Event>(item.Data, JsonSerializerOptions.Web)!);
        }

        return events;
    }

    private async Task<List<Turn>> GetTurnsAsync(HttpClient? client = null) =>
        (await (client ?? _client).GetFromJsonAsync<List<Turn>>(Url, Token))!;

    private async Task<string?> ReadDetailAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>(Token)).GetProperty("detail").GetString();

    private sealed record Rows(int Turns, int Answers, int Weeks, string Sessions, int MockExams);

    private sealed record Event(string Type, Guid? TurnId = null, string? Source = null);

    private sealed record Turn(Guid Id, string Message, string Reply, string[] Sources);
}
