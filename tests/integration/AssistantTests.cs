using System.Net;
using System.Net.Http.Json;
using System.Net.ServerSentEvents;
using System.Text.Encodings.Web;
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
            CreateQuestion(8, "crimes", "Crimes um"),
        ]);

    private static readonly JsonSerializerOptions ReadableJson = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private ApiFactory _api = null!;
    private HttpClient _client = null!;
    private AssistantScenario _scenario = null!;

    public static IEnumerable<string> ExamNoticeToolNames =>
        ["get_exam_notice", "get_progress", "get_study_week", "get_answered_questions", "get_mock_exams"];

    private static IEnumerable<string> ToolNames => ExamNoticeToolNames.Append("get_past_conversations");

    private CancellationToken Token => testContext.CancellationToken;

    [TestInitialize]
    public async Task StartAsync()
    {
        _api = await ApiFactory.CreateAsync(Token);
        AssistantScenario.MoveTo(_api, AssistantScenario.Monday, 8);
        await SampleData.LoadAsync(_api, [Court, SampleData.Agency, SampleData.Council], [Exam], Token);
        _client = await SignInAsync(Email);
        _scenario = CreateScenario(_client);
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
            ToolNames.Concat(["find_contests", "propose_day_off", "propose_study_session"]).ToArray(),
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
        var tutorUrl = $"/api/practice/questions/{await _scenario.AnswerAsync("Crase um", "E")}/tutor-turns";
        await ReadEventsAsync(await PostAsync(Message, url: tutorUrl));

        await _client.DeleteAsync(Url, Token);

        Assert.HasCount(1, await GetTurnsAsync(other));
        Assert.HasCount(1, (await _client.GetFromJsonAsync<List<Turn>>(tutorUrl, Token))!);
    }

    [TestMethod]
    public async Task Turns_OfTheQuestionTutorOrAnotherPerson_AreNotShownNorSent()
    {
        await AskAsync(client: await SignInAsync("bia@example.com"));
        var tutorUrl = $"/api/practice/questions/{await _scenario.AnswerAsync("Crase um", "E")}/tutor-turns";
        await ReadEventsAsync(await PostAsync(Message, url: tutorUrl));

        Assert.IsEmpty(await GetTurnsAsync());
        await AskAsync();
        Assert.IsEmpty(_api.Tutor.Prompts.Last().History);
        Assert.HasCount(1, (await _client.GetFromJsonAsync<List<Turn>>(tutorUrl, Token))!);
    }

    [TestMethod]
    public async Task Ask_LimitUsedUpInTheQuestionTutor_Returns429()
    {
        var tutorUrl = $"/api/practice/questions/{await _scenario.AnswerAsync("Crase um", "E")}/tutor-turns";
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
        var id = await _scenario.StartMockExamAsync();

        var response = await PostAsync(Message);

        Assert.AreEqual(HttpStatusCode.Conflict, response.StatusCode);
        Assert.AreEqual("Termine o simulado antes de falar com o assistente.", await ReadDetailAsync(response));
        Assert.IsEmpty(_api.Tutor.Prompts);
        await _scenario.SubmitMockExamAsync(id);
        await AskAsync();
    }

    [TestMethod]
    public async Task Ask_MockExamOutOfTime_IsAccepted()
    {
        await _scenario.StartMockExamAsync();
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
    public async Task Ask_MessageWithMoreThanOneLine_ReachesTheModelAsItWasWritten()
    {
        var response = await PostAsync("Primeira linha\n\tSegunda\r\nTerceira");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("Primeira linha\n\tSegunda\r\nTerceira", Assert.ContainsSingle(_api.Tutor.Prompts).Message);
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
        await _scenario.AnswerAsync("Crase um", "E");
        await _scenario.CompleteSessionAsync(await _scenario.PlanWeekAsync());
        await _scenario.SubmitMockExamAsync(await _scenario.StartMockExamAsync());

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

        var overall = Parse(results[1]).GetProperty("overall");
        Assert.AreEqual(0, overall.GetProperty("answered").GetInt32());
        Assert.IsFalse(overall.TryGetProperty("accuracyPercent", out _));
        Assert.Contains("Não há sessões montadas para esta semana.", results[2]);
        Assert.AreEqual(0, Parse(results[3]).GetProperty("total").GetInt32());
        Assert.Contains("A pessoa ainda não entregou nenhum simulado.", results[4]);
        Assert.Contains("Esta é a primeira conversa", results[5]);
    }

    [TestMethod]
    public async Task Tools_AndInstructions_AreTheSameForEveryone()
    {
        await StudyForThreeAsync();
        await AskAsync();
        await AskAsync(client: await SignInAsync("bia@example.com"));

        var prompts = _api.Tutor.Prompts.Select(DescribeFixedPart).ToList();

        Assert.AreEqual(prompts[0], prompts[1]);
        foreach (var name in new[] { "Tribunal", "Agência", "Conselho" })
        {
            Assert.DoesNotContain(name, prompts[0]);
        }
    }

    [TestMethod]
    public async Task Instructions_SayThereMayBeSeveralExamNoticesAndOneWeek()
    {
        await AskAsync();

        var instructions = _api.Tutor.Prompts.Last().Instructions;
        Assert.Contains("mais de um edital", instructions);
        Assert.Contains("uma semana só", instructions);
        Assert.Contains("qual edital é cada número", instructions);
    }

    [TestMethod]
    public async Task Instructions_TellToProposeInsteadOfSayingItChangedSomething()
    {
        await AskAsync();

        var instructions = _api.Tutor.Prompts.Last().Instructions;
        Assert.Contains("prepare a proposta", instructions);
        Assert.Contains("Nunca diga que mudou", instructions);
    }

    [TestMethod]
    public async Task Instructions_TellToLookUpEarlierConversationsAsMaterial()
    {
        await AskAsync();

        var instructions = _api.Tutor.Prompts.Last().Instructions;
        Assert.Contains("Nunca diga que não tem acesso", instructions);
        Assert.Contains("e das conversas de vocês neste app", instructions);
        Assert.Contains("as conversas anteriores", instructions);
    }

    [TestMethod]
    [DynamicData(nameof(ExamNoticeToolNames))]
    public async Task Tool_UnknownExamNotice_NamesTheOnesThePersonStudies(string tool)
    {
        await StudyForThreeAsync();

        var result = await RunAsync(tool, new { exam_notice = "Marinha" });

        Assert.AreEqual("A pessoa não estuda para esse edital.", result.GetProperty("message").GetString());
        Assert.AreEqual("Agência,Tribunal,Conselho", Join(result.GetProperty("examNotices")));
    }

    [TestMethod]
    [DynamicData(nameof(ExamNoticeToolNames))]
    public async Task Tool_ExamNoticeOfTheWrongType_IsIgnored(string tool)
    {
        var result = await RunAsync(tool, new { exam_notice = 5 });

        Assert.DoesNotContain("não estuda", result.GetRawText());
    }

    [TestMethod]
    public async Task Tools_OnlyRead()
    {
        await _scenario.AnswerAsync("Crase um", "E");
        await _scenario.CompleteSessionAsync(await _scenario.PlanWeekAsync());
        AssistantScenario.MoveTo(_api, AssistantScenario.Monday.AddDays(3), 8);
        var before = await CountRowsAsync();

        await RunEveryToolAsync();

        Assert.AreEqual(before with { Turns = before.Turns + 1 }, await CountRowsAsync());
    }

    [TestMethod]
    public async Task ExamNotice_HasTheDateTheDaysLeftAndTheWeightOfEachSubject()
    {
        var notice = await GetOnlyNoticeAsync();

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
        await _scenario.ChooseAsync("court", AssistantScenario.Monday.AddDays(10));

        Assert.AreEqual(10, (await GetOnlyNoticeAsync()).GetProperty("daysLeft").GetInt32());
    }

    [TestMethod]
    public async Task ExamNotice_WithoutDate_SaysNothingAboutIt()
    {
        await _scenario.ChooseAsync("agency");

        Assert.IsFalse((await GetOnlyNoticeAsync()).TryGetProperty("daysLeft", out _));
    }

    [TestMethod]
    public async Task ExamNotice_ExamAlreadyHappened_SaysSoInsteadOfCountingDays()
    {
        AssistantScenario.MoveTo(_api, new DateOnly(2027, 6, 15), 8);
        _client = await _api.CreateSignedInClientAsync(Email, Token);

        var notice = await GetOnlyNoticeAsync();

        Assert.IsTrue(notice.GetProperty("hasExamPassed").GetBoolean());
        Assert.IsFalse(notice.TryGetProperty("daysLeft", out _));
    }

    [TestMethod]
    [DataRow(null, "Agência 60,Tribunal 105,Conselho 195")]
    [DataRow("agencia", "Agência 60")]
    [DataRow("o edital do CONSELHO", "Conselho 195")]
    [DataRow("Tribunal e Conselho", "Tribunal 105,Conselho 195")]
    public async Task ExamNotice_SeveralGoals_AnswersForEachOneAsked(string? asked, string expected)
    {
        await StudyForThreeAsync();

        var result = await RunAsync("get_exam_notice", new { exam_notice = asked });

        Assert.AreEqual(
            expected,
            string.Join(',', result.GetProperty("examNotices").EnumerateArray()
                .Select(notice => $"{notice.GetProperty("name")} {notice.GetProperty("daysLeft")}")));
    }

    [TestMethod]
    public async Task Progress_WithoutTopic_HasTheTotalsAndTheWeakestTopicsFirst()
    {
        await _scenario.AnswerAsync("Crase um", "C");
        await _scenario.AnswerAsync("Crase dois", "C");
        await _scenario.AnswerAsync("Crase três", "E");
        await _scenario.AnswerAsync("Atos um", "A");

        var progress = await RunAsync("get_progress");

        var overall = progress.GetProperty("overall");
        Assert.AreEqual(7, overall.GetProperty("available").GetInt32());
        Assert.AreEqual(4, overall.GetProperty("answered").GetInt32());
        Assert.AreEqual(50, overall.GetProperty("accuracyPercent").GetInt32());
        Assert.AreEqual(0, overall.GetProperty("topicsNotStarted").GetInt32());
        var subjects = progress.GetProperty("byExamNotice")[0].GetProperty("subjects");
        Assert.AreEqual(67, subjects[0].GetProperty("accuracyPercent").GetInt32());
        CollectionAssert.AreEqual(
            new[] { "Atos administrativos", "Crase" },
            progress.GetProperty("weakestTopics").EnumerateArray()
                .Select(topic => topic.GetProperty("name").GetString())
                .ToArray());
    }

    [TestMethod]
    public async Task Progress_SeveralGoals_CountsASharedQuestionOnceAndNamesEveryNotice()
    {
        await StudyForThreeAsync();
        await _scenario.AnswerAsync("Crase um", "E");
        await _scenario.AnswerAsync("Atos dois", "C");
        await _scenario.AnswerAsync("Crimes um", "C");

        var progress = await RunAsync("get_progress");

        var overall = progress.GetProperty("overall");
        Assert.AreEqual("Agência,Tribunal,Conselho", Join(overall.GetProperty("examNotices")));
        Assert.AreEqual("8 3 2 67", DescribeTotals(overall));
        CollectionAssert.AreEqual(
            new[] { "Agência 5 1 0 0", "Tribunal 7 2 1 50", "Conselho 3 2 2 100" },
            progress.GetProperty("byExamNotice").EnumerateArray()
                .Select(notice => $"{notice.GetProperty("examNotice")} {DescribeTotals(notice)}")
                .ToArray());
        var weakest = Assert.ContainsSingle(progress.GetProperty("weakestTopics").EnumerateArray());
        Assert.AreEqual("Agência,Tribunal", Join(weakest.GetProperty("examNotices")));
    }

    [TestMethod]
    public async Task Progress_OneOfSeveralGoals_HasOnlyItsNumbers()
    {
        await StudyForThreeAsync();
        await _scenario.AnswerAsync("Crase um", "E");
        await _scenario.AnswerAsync("Crimes um", "C");

        var progress = await RunAsync("get_progress", new { exam_notice = "conselho" });

        Assert.AreEqual("Conselho", Join(progress.GetProperty("overall").GetProperty("examNotices")));
        Assert.AreEqual("3 1 1 100", DescribeTotals(progress.GetProperty("overall")));
        Assert.AreEqual(1, progress.GetProperty("byExamNotice").GetArrayLength());
        Assert.AreEqual(0, progress.GetProperty("weakestTopics").GetArrayLength());
    }

    [TestMethod]
    public async Task Progress_TopicInTwoGoals_AppearsOnceWithBothNames()
    {
        await StudyForThreeAsync();

        var progress = await RunAsync("get_progress", new { topic = "crase" });

        var topic = Assert.ContainsSingle(progress.GetProperty("topics").EnumerateArray());
        Assert.AreEqual("Agência,Tribunal", Join(topic.GetProperty("examNotices")));
        Assert.AreEqual(5, topic.GetProperty("available").GetInt32());
    }

    [TestMethod]
    public async Task Progress_ExamAlreadyHappened_StaysInTheNumbers()
    {
        await StudyForThreeAsync();
        AssistantScenario.MoveTo(_api, new DateOnly(2027, 6, 15), 8);
        _client = await _api.CreateSignedInClientAsync(Email, Token);

        var overall = (await RunAsync("get_progress")).GetProperty("overall");

        Assert.AreEqual("Conselho,Agência,Tribunal", Join(overall.GetProperty("examNotices")));
        Assert.AreEqual(8, overall.GetProperty("available").GetInt32());
    }

    [TestMethod]
    public async Task Progress_AnotherPersonWithOtherGoals_IsNotMixedIn()
    {
        await StudyForThreeAsync();
        await _scenario.AnswerAsync("Crase um", "E");
        var other = await SignInAsync("bia@example.com");

        var overall = (await RunAsync("get_progress", client: other)).GetProperty("overall");

        Assert.AreEqual("Tribunal", Join(overall.GetProperty("examNotices")));
        Assert.AreEqual(0, overall.GetProperty("answered").GetInt32());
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

        Assert.AreEqual("Esse assunto não está nestes editais.", result.GetProperty("message").GetString());
        var notice = result.GetProperty("examNotices")[0];
        Assert.AreEqual("Tribunal", notice.GetProperty("name").GetString());
        Assert.AreEqual("Língua Portuguesa,Direito Administrativo", Join(notice.GetProperty("subjects")));
    }

    [TestMethod]
    [DataRow("get_progress")]
    [DataRow("get_answered_questions")]
    public async Task Tool_TopicOfAnotherGoal_IsNotInTheOneAsked(string tool)
    {
        await StudyForThreeAsync();

        var result = await RunAsync(tool, new { topic = "crase", exam_notice = "Conselho" });

        var notice = Assert.ContainsSingle(result.GetProperty("examNotices").EnumerateArray());
        Assert.AreEqual("Conselho", notice.GetProperty("name").GetString());
        Assert.AreEqual("Direito Administrativo,Direito Penal", Join(notice.GetProperty("subjects")));
    }

    [TestMethod]
    public async Task Tool_InputOfTheWrongType_IsIgnored()
    {
        await _scenario.AnswerAsync("Crase um", "E");

        var result = await RunAsync("get_answered_questions", new { topic = 5, only_wrong = "sim", skip = -3 });

        Assert.AreEqual(1, result.GetProperty("total").GetInt32());
        Assert.AreEqual(1, result.GetProperty("questions").GetArrayLength());
    }

    [TestMethod]
    public async Task Questions_OnlyAnsweredOnesAppear()
    {
        await _scenario.AnswerAsync("Crase um", "E");
        await _scenario.AnswerAsync("Crase dois", "C");
        await CreateScenario(await SignInAsync("bia@example.com")).AnswerAsync("Crase três", "E");

        var wrong = await RunAsync("get_answered_questions");
        var all = await RunAsync("get_answered_questions", new { only_wrong = false });

        CollectionAssert.AreEqual(new[] { "Crase um" }, GetStatements(wrong));
        CollectionAssert.AreEquivalent(new[] { "Crase um", "Crase dois" }, GetStatements(all));
    }

    [TestMethod]
    public async Task Questions_HaveEverythingNeededToExplainThem()
    {
        await _scenario.AnswerAsync("Crase um", "E");
        _api.Clock.Now += TimeSpan.FromMinutes(1);
        await _scenario.AnswerAsync("Atos um", "A");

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
            await _scenario.AnswerAsync(statement, "E");
            _api.Clock.Now += TimeSpan.FromMinutes(1);
        }

        var first = await RunAsync("get_answered_questions", new { topic = "crase" });
        var next = await RunAsync("get_answered_questions", new { topic = "crase", skip = 3 });

        Assert.AreEqual(4, first.GetProperty("total").GetInt32());
        CollectionAssert.AreEqual(new[] { "Crase quatro", "Crase três", "Crase dois" }, GetStatements(first));
        CollectionAssert.AreEqual(new[] { "Crase um" }, GetStatements(next));
    }

    [TestMethod]
    [DataRow(null, "Atos dois:Tribunal+Conselho,Crase um:Agência+Tribunal,Crimes um:Conselho")]
    [DataRow("Conselho", "Atos dois:Conselho,Crimes um:Conselho")]
    [DataRow("Agência", "Crase um:Agência")]
    public async Task Questions_SeveralGoals_ComeOnceWithTheirNotices(string? asked, string expected)
    {
        await StudyForThreeAsync();
        foreach (var statement in new[] { "Crase um", "Atos dois", "Crimes um" })
        {
            await _scenario.AnswerAsync(statement, "E");
        }

        var result = await RunAsync("get_answered_questions", new { exam_notice = asked });

        var questions = result.GetProperty("questions").EnumerateArray()
            .Select(question =>
                $"{question.GetProperty("statement")}:{Join(question.GetProperty("examNotices"), '+')}")
            .Order(StringComparer.Ordinal)
            .ToList();
        Assert.AreEqual(expected, string.Join(',', questions));
        Assert.AreEqual(questions.Count, result.GetProperty("total").GetInt32());
        Assert.AreEqual(asked ?? "Agência,Tribunal,Conselho", Join(result.GetProperty("examNotices")));
    }

    [TestMethod]
    public async Task StudyWeek_SeveralGoals_IsOneWeekWithTheNoticesOfEachSession()
    {
        await StudyForThreeAsync();
        await _scenario.PlanWeekAsync();

        var sessions = (await RunAsync("get_study_week")).GetProperty("sessions").EnumerateArray().ToList();

        Assert.HasCount(3, sessions);
        var crase = sessions.First(session => session.GetProperty("topicName").GetString() == "Crase");
        Assert.AreEqual("Agência,Tribunal", Join(crase.GetProperty("examNotices")));
    }

    [TestMethod]
    public async Task StudyWeek_OneOfSeveralGoals_HasOnlyItsSessions()
    {
        await StudyForThreeAsync();
        await _scenario.PlanWeekAsync();

        var sessions = (await RunAsync("get_study_week", new { exam_notice = "agencia" })).GetProperty("sessions");

        Assert.AreNotEqual(0, sessions.GetArrayLength());
        Assert.IsTrue(sessions.EnumerateArray()
            .All(session => Join(session.GetProperty("examNotices")).Contains("Agência", StringComparison.Ordinal)));
    }

    [TestMethod]
    public async Task StudyWeek_GoalNotInTheWeek_SaysThereIsNoSessionForIt()
    {
        await _scenario.PlanWeekAsync();
        await _scenario.StudyAlsoAsync("agency", AssistantScenario.Monday.AddDays(60));

        var week = await RunAsync("get_study_week", new { exam_notice = "agencia" });

        Assert.AreEqual("Nenhuma sessão desta semana é de: Agência.", week.GetProperty("message").GetString());
    }

    [TestMethod]
    public async Task StudyWeek_ShowsWhatWasDoneMissedAndIsStillToCome()
    {
        await _scenario.CompleteSessionAsync(await _scenario.PlanWeekAsync());
        AssistantScenario.MoveTo(_api, AssistantScenario.Monday.AddDays(2), 8);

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
        await _scenario.CompleteSessionAsync(await _scenario.PlanWeekAsync());
        await _scenario.ChooseAsync("agency", AssistantScenario.Monday.AddDays(60));

        Assert.IsTrue((await RunAsync("get_study_week")).TryGetProperty("message", out _));
    }

    [TestMethod]
    public async Task StudyWeek_GoalAddedAfterPlanning_IsStillShown()
    {
        await _scenario.PlanWeekAsync();
        await _scenario.StudyAlsoAsync("agency", AssistantScenario.Monday.AddDays(60));

        Assert.IsTrue((await RunAsync("get_study_week")).TryGetProperty("sessions", out _));
    }

    [TestMethod]
    public async Task StudyWeek_GoalRemovedAfterPlanning_IsNotShown()
    {
        await _scenario.StudyAlsoAsync("agency", AssistantScenario.Monday.AddDays(60));
        await _scenario.PlanWeekAsync();
        await _scenario.StopStudyingAsync("agency");

        Assert.IsTrue((await RunAsync("get_study_week")).TryGetProperty("message", out _));
    }

    [TestMethod]
    public async Task MockExams_HaveTheScoreAndTheSubjectsOfTheLatest()
    {
        await _scenario.SubmitMockExamAsync(await _scenario.StartMockExamAsync());

        var result = await RunAsync("get_mock_exams");

        Assert.AreEqual(1, result.GetProperty("total").GetInt32());
        var mockExam = result.GetProperty("mockExams")[0];
        Assert.AreEqual("Tribunal", mockExam.GetProperty("examNotice").GetString());
        Assert.AreEqual("2027-03-01", mockExam.GetProperty("date").GetString());
        Assert.AreEqual(0, mockExam.GetProperty("scorePercent").GetInt32());
        Assert.AreEqual(
            mockExam.GetProperty("questionCount").GetInt32(),
            result.GetProperty("latest").GetProperty("blank").GetInt32());
        Assert.AreEqual(2, result.GetProperty("latest").GetProperty("subjects").GetArrayLength());
    }

    [TestMethod]
    [DataRow(null, 2, "Conselho,Tribunal", "Conselho")]
    [DataRow("tribunal", 1, "Tribunal", "Tribunal")]
    public async Task MockExams_SeveralGoals_NameTheNoticeOfEachOne(
        string? asked, int total, string expected, string latest)
    {
        await StudyForThreeAsync();
        await SubmitMockExamsOfTwoNoticesAsync();

        var result = await RunAsync("get_mock_exams", new { exam_notice = asked });

        Assert.AreEqual(total, result.GetProperty("total").GetInt32());
        Assert.AreEqual(
            expected,
            string.Join(',', result.GetProperty("mockExams").EnumerateArray()
                .Select(mockExam => mockExam.GetProperty("examNotice").GetString())));
        Assert.AreEqual(latest, result.GetProperty("latest").GetProperty("examNotice").GetString());
        Assert.IsTrue(result.GetProperty("totalByExamNotice").EnumerateArray()
            .All(notice => notice.GetProperty("total").GetInt32() == 1));
    }

    [TestMethod]
    public async Task MockExams_NoneOfTheNoticeAsked_SaysSo()
    {
        await StudyForThreeAsync();
        await SubmitMockExamsOfTwoNoticesAsync();

        var result = await RunAsync("get_mock_exams", new { exam_notice = "agencia" });

        Assert.AreEqual(
            "A pessoa ainda não entregou nenhum simulado de: Agência.",
            result.GetProperty("message").GetString());
    }

    [TestMethod]
    public async Task MockExams_GoalRemoved_StillAppearWithItsName()
    {
        await StudyForThreeAsync();
        await SubmitMockExamsOfTwoNoticesAsync();
        await _scenario.StopStudyingAsync("council");

        var latest = (await RunAsync("get_mock_exams")).GetProperty("latest");

        Assert.AreEqual("Conselho", latest.GetProperty("examNotice").GetString());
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

    private static string DescribeFixedPart(TutorPrompt prompt) =>
        JsonSerializer.Serialize(new
        {
            prompt.Instructions,
            Tools = prompt.Tools.Select(tool => new { tool.Name, tool.Description, tool.Source, tool.Parameters }),
        }, ReadableJson);

    private static string DescribeTotals(JsonElement totals) => string.Join(
        ' ',
        new[] { "available", "answered", "correct", "accuracyPercent" }.Select(name => totals.GetProperty(name)));

    private static string Join(JsonElement names, char separator = ',') =>
        string.Join(separator, names.EnumerateArray().Select(name => name.GetString()));

    private static JsonElement Parse(string json) => JsonSerializer.Deserialize<JsonElement>(json);

    private static string?[] GetStatements(JsonElement result) =>
    [
        .. result.GetProperty("questions").EnumerateArray()
            .Select(question => question.GetProperty("statement").GetString()),
    ];

    private AssistantScenario CreateScenario(HttpClient client) => new(_api, client, Token);

    private async Task<HttpClient> SignInAsync(string email)
    {
        var client = await _api.CreateSignedInClientAsync(email, Token);
        await CreateScenario(client).ChooseAsync("court");
        return client;
    }

    private async Task StudyForThreeAsync()
    {
        await _scenario.StudyAlsoAsync("agency", AssistantScenario.Monday.AddDays(60));
        await _scenario.StudyAlsoAsync("council");
    }

    private async Task SubmitMockExamsOfTwoNoticesAsync()
    {
        await _scenario.SubmitMockExamAsync(await _scenario.StartMockExamAsync("court"));
        _api.Clock.Now += TimeSpan.FromMinutes(1);
        await _scenario.SubmitMockExamAsync(await _scenario.StartMockExamAsync("council", questionCount: 3));
    }

    private async Task<JsonElement> GetOnlyNoticeAsync() =>
        Assert.ContainsSingle((await RunAsync("get_exam_notice")).GetProperty("examNotices").EnumerateArray());

    private async Task<JsonElement> RunAsync(string tool, object? input = null, HttpClient? client = null)
    {
        _api.Tutor.ToolCalls = [new(tool, input)];
        await AskAsync(client: client);
        return Parse(_api.Tutor.ToolResults[^1]);
    }

    private async Task<IReadOnlyList<string>> RunEveryToolAsync()
    {
        _api.Tutor.ToolCalls = [.. ToolNames.Select(name => new FakeTutorModel.ToolCall(name))];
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
