using System.Net;
using System.Net.Http.Json;
using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Passway.Api.Tutor;
using Passway.Data.Entities;
using Passway.Domain.Exams;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class TutorTests(TestContext testContext)
{
    private const string Email = "ana@example.com";

    private const string Message = "Por que errei?";

    private const string FullReply = "O item troca a regra pela exceção.";

    private static readonly ExamFile Exam = new(
        "exam",
        "Cebraspe",
        "STM",
        "Técnico",
        2026,
        "https://example.com/e.pdf",
        [new("1", "Texto de apoio.")],
        [
            CreateQuestion(1, "crase", "Verdadeiro ou falso", "C") with
            {
                Passage = "1",
                Command = "Julgue o item.",
            },
            CreateQuestion(2, "atos", "Múltipla escolha", "B") with
            {
                Type = QuestionType.MultipleChoice,
                Options = [new("A", "Primeira"), new("B", "Segunda")],
            },
            CreateQuestion(3, "crase", "Anulada", null) with { IsVoided = true },
            CreateQuestion(4, "crimes", "Penal", "C"),
        ]);

    private ApiFactory _api = null!;
    private HttpClient _client = null!;

    private CancellationToken Token => testContext.CancellationToken;

    [TestInitialize]
    public async Task StartAsync()
    {
        _api = await ApiFactory.CreateAsync(Token);
        await SampleData.LoadAsync(
            _api,
            [SampleData.Court, SampleData.Agency, SampleData.Council],
            [Exam],
            Token);
        _client = await SignInAsync(Email, "court");
    }

    [TestCleanup]
    public async Task StopAsync() => await _api.DisposeAsync();

    [TestMethod]
    public async Task Ask_AnsweredQuestion_StreamsTheReplyAndKeepsIt()
    {
        var url = await AnswerAsync("Verdadeiro ou falso", "E");

        var events = await AskAsync(url);

        CollectionAssert.AreEqual(new[] { "delta", "delta", "done" }, events.Select(item => item.Type).ToArray());
        Assert.AreEqual(FullReply, string.Concat(events.Select(item => item.Text)));
        var turn = Assert.ContainsSingle(await GetTurnsAsync(url));
        Assert.AreEqual(new Turn(events[^1].TurnId!.Value, Message, FullReply), turn);
    }

    [TestMethod]
    public async Task Ask_TwoGoals_AnswersAboutQuestionsOfEither()
    {
        var response = await _client.PutAsJsonAsync(
            "/api/study-goals/agency",
            new { examDate = _api.Clock.Now.AddDays(30).ToString("yyyy-MM-dd", null), priority = "Normal" },
            Token);
        response.EnsureSuccessStatusCode();

        await AskAsync(await AnswerAsync("Verdadeiro ou falso", "E"));
        await AskAsync(await AnswerAsync("Múltipla escolha", "A"));

        Assert.HasCount(2, _api.Tutor.Prompts);
    }

    [TestMethod]
    public async Task Ask_ThreeGoals_AnswersAboutQuestionsOfAnyUntilTheGoalIsRemoved()
    {
        await SaveGoalAsync("agency");
        await SaveGoalAsync("council");
        var shared = await AnswerAsync("Múltipla escolha", "A");
        var penal = await AnswerAsync("Penal", "E");

        await AskAsync(await AnswerAsync("Verdadeiro ou falso", "E"));
        await AskAsync(shared);
        await AskAsync(penal);
        (await _client.DeleteAsync("/api/study-goals/council", Token)).EnsureSuccessStatusCode();

        Assert.AreEqual(HttpStatusCode.NotFound, (await PostAsync(penal, Message)).StatusCode);
        await AskAsync(shared);
        Assert.HasCount(4, _api.Tutor.Prompts);
    }

    [TestMethod]
    public async Task Ask_ExamAlreadyHappened_IsStillAnswered()
    {
        await SaveGoalAsync("council");
        var url = await AnswerAsync("Verdadeiro ou falso", "E");
        _api.Clock.Now = new DateTimeOffset(2027, 6, 15, 12, 0, 0, TimeSpan.Zero);
        _client = await _api.CreateSignedInClientAsync(Email, Token);

        await AskAsync(url);

        Assert.HasCount(1, _api.Tutor.Prompts);
    }

    [TestMethod]
    public async Task Ask_QuestionOfAnotherPersonsGoal_Returns404()
    {
        await SaveGoalAsync("council");
        var url = await AnswerAsync("Penal", "E");
        var other = await SignInAsync("bia@example.com", "court");

        Assert.AreEqual(HttpStatusCode.NotFound, (await PostAsync(url, Message, other)).StatusCode);
        Assert.IsEmpty(_api.Tutor.Prompts);
    }

    [TestMethod]
    public async Task Ask_StoresWhatItCost()
    {
        await AskAsync(await AnswerAsync("Verdadeiro ou falso", "E"));

        await using var db = _api.CreateContext();
        var turn = await db.TutorTurns.SingleAsync(Token);
        Assert.AreEqual("fake-model", turn.Model);
        Assert.AreEqual(900, turn.InputTokens);
        Assert.AreEqual(700, turn.CachedInputTokens);
        Assert.AreEqual(120, turn.OutputTokens);
    }

    [TestMethod]
    public async Task Ask_TrueOrFalse_TellsTheTutorEverythingAboutTheQuestion()
    {
        await AskAsync(await AnswerAsync("Verdadeiro ou falso", "E"));

        var prompt = Assert.ContainsSingle(_api.Tutor.Prompts);
        Assert.AreEqual(Message, prompt.Message);
        Assert.IsEmpty(prompt.History);
        string[] expected =
        [
            "Língua Portuguesa",
            "Crase",
            "Cebraspe",
            "Texto de apoio.",
            "Julgue o item.",
            "Verdadeiro ou falso",
            "<gabarito_oficial>Certo</gabarito_oficial>",
            "<resposta_da_pessoa>Errado</resposta_da_pessoa>",
        ];
        foreach (var text in expected)
        {
            Assert.Contains(text, prompt.QuestionContext!);
        }
    }

    [TestMethod]
    public async Task Ask_MultipleChoice_TellsTheTutorTheOptions()
    {
        await AskAsync(await AnswerAsync("Múltipla escolha", "A"));

        var context = Assert.ContainsSingle(_api.Tutor.Prompts).QuestionContext!;
        Assert.Contains("A) Primeira", context);
        Assert.Contains("B) Segunda", context);
        Assert.Contains("<gabarito_oficial>B</gabarito_oficial>", context);
        Assert.Contains("<resposta_da_pessoa>A</resposta_da_pessoa>", context);
    }

    [TestMethod]
    public async Task Ask_AnsweredTwice_TellsTheTutorTheLastChoice()
    {
        await AnswerAsync("Múltipla escolha", "A");
        _api.Clock.Now += TimeSpan.FromMinutes(1);

        await AskAsync(await AnswerAsync("Múltipla escolha", "B"));

        Assert.Contains(
            "<resposta_da_pessoa>B</resposta_da_pessoa>",
            Assert.ContainsSingle(_api.Tutor.Prompts).QuestionContext!);
    }

    [TestMethod]
    public async Task Ask_DoesNotTellTheTutorWhoIsAsking()
    {
        await AskAsync(await AnswerAsync("Verdadeiro ou falso", "E"));

        await using var db = _api.CreateContext();
        var userId = await db.Users.Select(user => user.Id).SingleAsync(Token);
        var sent = JsonSerializer.Serialize(Assert.ContainsSingle(_api.Tutor.Prompts));
        Assert.DoesNotContain(Email, sent);
        Assert.DoesNotContain($"{userId}", sent);
    }

    [TestMethod]
    public async Task Ask_Again_CarriesTheConversation()
    {
        var url = await AnswerAsync("Verdadeiro ou falso", "E");
        await AskAsync(url);
        _api.Clock.Now += TimeSpan.FromSeconds(1);

        await AskAsync(url, "Dê um exemplo");

        var prompt = _api.Tutor.Prompts.Last();
        Assert.AreEqual("Dê um exemplo", prompt.Message);
        Assert.AreEqual(new TutorExchange(Message, FullReply), Assert.ContainsSingle(prompt.History));
    }

    [TestMethod]
    public async Task Ask_LongConversation_CarriesOnlyTheLastTenTurnsInOrder()
    {
        var url = await AnswerAsync("Verdadeiro ou falso", "E");
        for (var number = 1; number <= 11; number++)
        {
            await AskAsync(url, $"Pergunta {number}");
            _api.Clock.Now += TimeSpan.FromMinutes(1);
        }

        await AskAsync(url, "Última");

        CollectionAssert.AreEqual(
            Enumerable.Range(2, 10).Select(number => $"Pergunta {number}").ToArray(),
            _api.Tutor.Prompts.Last().History.Select(exchange => exchange.Message).ToArray());
    }

    [TestMethod]
    public async Task Ask_QuestionNotAnswered_Returns409WithoutCallingTheTutor()
    {
        var url = await GetUrlAsync("Verdadeiro ou falso");

        var response = await PostAsync(url, Message);

        Assert.AreEqual(HttpStatusCode.Conflict, response.StatusCode);
        Assert.AreEqual("Responda à questão antes de tirar dúvidas.", await ReadDetailAsync(response));
        Assert.IsEmpty(_api.Tutor.Prompts);
    }

    [TestMethod]
    public async Task Ask_AnsweredOnlyByAnotherPerson_Returns409()
    {
        var url = await AnswerAsync("Verdadeiro ou falso", "E");
        var other = await SignInAsync("bia@example.com", "court");

        var response = await PostAsync(url, Message, other);

        Assert.AreEqual(HttpStatusCode.Conflict, response.StatusCode);
    }

    [TestMethod]
    public async Task Ask_WithoutExamNotice_Returns409()
    {
        var url = await GetUrlAsync("Verdadeiro ou falso");
        var other = await _api.CreateSignedInClientAsync("bia@example.com", Token);

        var response = await PostAsync(url, Message, other);

        Assert.AreEqual(HttpStatusCode.Conflict, response.StatusCode);
        Assert.AreEqual("Escolha um edital antes de tirar dúvidas.", await ReadDetailAsync(response));
    }

    [TestMethod]
    public async Task Ask_VoidedQuestion_Returns404()
    {
        var response = await PostAsync(await GetUrlAsync("Anulada"), Message);

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public async Task Ask_QuestionOutsideTheExamNotice_Returns404()
    {
        var other = await SignInAsync("bia@example.com", "agency");

        var response = await PostAsync(await GetUrlAsync("Múltipla escolha"), Message, other);

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public async Task Ask_UnknownQuestion_Returns404()
    {
        var response = await PostAsync(CreateUrl(Guid.NewGuid()), Message);

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("com\u0000nulo")]
    public async Task Ask_InvalidMessage_Returns400(string message)
    {
        var response = await PostAsync(await AnswerAsync("Verdadeiro ou falso", "E"), message);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.IsEmpty(_api.Tutor.Prompts);
    }

    [TestMethod]
    public async Task Ask_MessageWithMoreThanOneLine_ReachesTheModelAsItWasWritten()
    {
        var response = await PostAsync(await AnswerAsync("Verdadeiro ou falso", "E"), "Primeira linha\n\tSegunda\r\nTerceira");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("Primeira linha\n\tSegunda\r\nTerceira", Assert.ContainsSingle(_api.Tutor.Prompts).Message);
    }

    [TestMethod]
    [DataRow(1000, HttpStatusCode.OK)]
    [DataRow(1001, HttpStatusCode.BadRequest)]
    public async Task Ask_LongMessage_IsAcceptedUpToTheLimit(int length, HttpStatusCode expected)
    {
        var response = await PostAsync(await AnswerAsync("Verdadeiro ou falso", "E"), new string('a', length));

        Assert.AreEqual(expected, response.StatusCode);
    }

    [TestMethod]
    public async Task Ask_TooManyInAMinute_Returns429UntilTheMinutePasses()
    {
        var url = await AnswerAsync("Verdadeiro ou falso", "E");
        await AddTurnsAsync(10, TimeSpan.Zero);

        var refused = await PostAsync(url, Message);
        _api.Clock.Now += TimeSpan.FromMinutes(1);
        var accepted = await PostAsync(url, Message);

        Assert.AreEqual(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.AreEqual(
            "Muitas perguntas seguidas. Espere um minuto e tente de novo.",
            await ReadDetailAsync(refused));
        Assert.AreEqual(HttpStatusCode.OK, accepted.StatusCode);
    }

    [TestMethod]
    public async Task Ask_TooManyInADay_Returns429UntilTheDayPasses()
    {
        var url = await AnswerAsync("Verdadeiro ou falso", "E");
        await AddTurnsAsync(50, TimeSpan.FromHours(1));

        var refused = await PostAsync(url, Message);
        _api.Clock.Now += TimeSpan.FromHours(23);
        var accepted = await PostAsync(url, Message);

        Assert.AreEqual(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.AreEqual(
            "Você chegou ao limite de 50 perguntas em 24 horas. Volte mais tarde.",
            await ReadDetailAsync(refused));
        Assert.AreEqual(HttpStatusCode.OK, accepted.StatusCode);
    }

    [TestMethod]
    public async Task Ask_AnotherPersonAtTheLimit_IsNotAffected()
    {
        var url = await AnswerAsync("Verdadeiro ou falso", "E");
        await AddTurnsAsync(10, TimeSpan.Zero);
        var other = await SignInAsync("bia@example.com", "court");
        await AnswerAsync("Verdadeiro ou falso", "E", other);

        var response = await PostAsync(url, Message, other);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [TestMethod]
    public async Task Ask_ManyAtOnceNearTheLimit_AcceptsOnlyWhatFits()
    {
        var url = await AnswerAsync("Verdadeiro ou falso", "E");
        await AddTurnsAsync(8, TimeSpan.Zero);

        var responses = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => PostAsync(url, Message)));

        Assert.AreEqual(2, responses.Count(response => response.StatusCode == HttpStatusCode.OK));
        Assert.AreEqual(2, _api.Tutor.Prompts.Count);
    }

    [TestMethod]
    [DataRow(TutorFailure.Interrupted, "A explicação parou no meio. Tente de novo.")]
    [DataRow(TutorFailure.Declined, "A IA não pôde responder a isso. Tente perguntar de outro jeito.")]
    public async Task Ask_TutorGivesUp_SaysSoAndKeepsNothing(TutorFailure failure, string expected)
    {
        var url = await AnswerAsync("Verdadeiro ou falso", "E");
        _api.Tutor.Failure = new TutorModelException(failure);

        var events = await AskAsync(url);

        Assert.AreEqual(new Event("failed", Message: expected), events[^1]);
        Assert.IsEmpty(await GetTurnsAsync(url));
    }

    [TestMethod]
    public async Task Ask_TutorIsDown_SaysSoAndTheFailureCountsTowardsTheLimit()
    {
        var url = await AnswerAsync("Verdadeiro ou falso", "E");
        await AddTurnsAsync(9, TimeSpan.Zero);
        _api.Tutor.Failure = new HttpRequestException("529");

        var events = await AskAsync(url);
        var next = await PostAsync(url, Message);

        Assert.AreEqual("failed", events[^1].Type);
        Assert.AreEqual(HttpStatusCode.TooManyRequests, next.StatusCode);
    }

    [TestMethod]
    public async Task Ask_EmptyReply_IsAFailure()
    {
        var url = await AnswerAsync("Verdadeiro ou falso", "E");
        _api.Tutor.Pieces = [];

        var events = await AskAsync(url);

        Assert.AreEqual("failed", Assert.ContainsSingle(events).Type);
        Assert.IsEmpty(await GetTurnsAsync(url));
    }

    [TestMethod]
    public async Task Ask_FailedTurn_IsNotSentInTheNextOne()
    {
        var url = await AnswerAsync("Verdadeiro ou falso", "E");
        _api.Tutor.Failure = new TutorModelException(TutorFailure.Interrupted);
        await AskAsync(url);
        _api.Tutor.Failure = null;

        await AskAsync(url);

        Assert.IsEmpty(_api.Tutor.Prompts.Last().History);
    }

    [TestMethod]
    public async Task Ask_PersonLeavesInTheMiddle_StopsTheTutorAndKeepsNothing()
    {
        var url = await AnswerAsync("Verdadeiro ou falso", "E");
        _api.Tutor.NeverEnds = true;
        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(Token);

        await Assert.ThrowsAsync<OperationCanceledException>(async () =>
        {
            using var response = await PostAsync(url, Message, cancellationToken: leaving.Token);
            await foreach (var _ in ReadAsync(response, leaving.Token))
            {
                await leaving.CancelAsync();
            }
        });

        await _api.Tutor.Cancelled.WaitAsync(TimeSpan.FromSeconds(10), Token);
        Assert.IsEmpty(await GetTurnsAsync(url));
    }

    [TestMethod]
    public async Task Turns_OfAnotherPersonOrQuestion_AreNotShown()
    {
        var url = await AnswerAsync("Verdadeiro ou falso", "E");
        await AskAsync(url);
        var other = await SignInAsync("bia@example.com", "court");
        await AnswerAsync("Verdadeiro ou falso", "E", other);

        Assert.IsEmpty(await GetTurnsAsync(url, other));
        Assert.IsEmpty(await GetTurnsAsync(await GetUrlAsync("Múltipla escolha")));
        await AskAsync(url, client: other);
        Assert.IsEmpty(_api.Tutor.Prompts.Last().History);
    }

    [TestMethod]
    public async Task Ask_LogsTheFailureButNothingPrivate()
    {
        var logs = new RecordingLoggerProvider();
        await using var api = _api.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Trace).AddProvider(logs))));
        var url = await AnswerAsync("Verdadeiro ou falso", "E");
        _api.Tutor.Failure = new HttpRequestException("segredo do provedor");
        var client = api.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        var token = await _api.RequestTokenAsync(client, Email, Token);
        await client.PostAsJsonAsync("/api/auth/magic-link/verify", new { token }, Token);

        var response = await PostAsync(url, "pergunta sigilosa", client);

        Assert.Contains("failed", await response.Content.ReadAsStringAsync(Token));
        var written = string.Join('\n', logs.Lines);
        Assert.Contains(nameof(HttpRequestException), written);
        Assert.DoesNotContain("segredo do provedor", written);
        Assert.DoesNotContain("pergunta sigilosa", written);
        Assert.DoesNotContain(_api.Tutor.Pieces[0], written);
    }

    private static QuestionFile CreateQuestion(int number, string topic, string statement, string? answer) =>
        new(
            number,
            QuestionType.TrueFalse,
            Command: null,
            statement,
            Options: [],
            answer,
            IsVoided: false,
            Passage: null,
            topic,
            UnusableReason: null);

    private static string CreateUrl(Guid questionId) => $"/api/practice/questions/{questionId}/tutor-turns";

    private static async IAsyncEnumerable<Event> ReadAsync(
        HttpResponseMessage response,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        await foreach (var item in SseParser.Create(stream).EnumerateAsync(cancellationToken))
        {
            yield return JsonSerializer.Deserialize<Event>(item.Data, JsonSerializerOptions.Web)!;
        }
    }

    private async Task<HttpClient> SignInAsync(string email, string examNotice)
    {
        var client = await _api.CreateSignedInClientAsync(email, Token);
        var response = await client.PutAsJsonAsync("/api/study-goal", new { examNoticeSlug = examNotice }, Token);
        response.EnsureSuccessStatusCode();
        return client;
    }

    private async Task SaveGoalAsync(string examNotice)
    {
        var response = await _client.PutAsJsonAsync(
            $"/api/study-goals/{examNotice}",
            new { examDate = (DateOnly?)null, priority = "Normal" },
            Token);
        response.EnsureSuccessStatusCode();
    }

    private async Task<Guid> GetQuestionIdAsync(string statement)
    {
        await using var db = _api.CreateContext();
        return await db.Questions
            .Where(question => question.Statement == statement)
            .Select(question => question.Id)
            .SingleAsync(Token);
    }

    private async Task<string> GetUrlAsync(string statement) => CreateUrl(await GetQuestionIdAsync(statement));

    private async Task<string> AnswerAsync(string statement, string choice, HttpClient? client = null)
    {
        var questionId = await GetQuestionIdAsync(statement);
        var response = await (client ?? _client).PostWithKeyAsync(
            IdempotentRequests.AnswersUrl,
            new { questionId, choice },
            Token);
        response.EnsureSuccessStatusCode();
        return CreateUrl(questionId);
    }

    private async Task AddTurnsAsync(int count, TimeSpan age)
    {
        await using var db = _api.CreateContext();
        var userId = await db.Users.Where(user => user.Email == Email).Select(user => user.Id).SingleAsync(Token);
        var questionId = await GetQuestionIdAsync("Verdadeiro ou falso");
        db.TutorTurns.AddRange(Enumerable.Range(0, count).Select(_ => new TutorTurn
        {
            UserId = userId,
            QuestionId = questionId,
            Message = Message,
            AskedAt = _api.Clock.Now - age,
        }));
        await db.SaveChangesAsync(Token);
    }

    private Task<HttpResponseMessage> PostAsync(
        string url,
        string message,
        HttpClient? client = null,
        CancellationToken? cancellationToken = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(new { message }) };
        return (client ?? _client).SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken ?? Token);
    }

    private async Task<List<Event>> AskAsync(string url, string message = Message, HttpClient? client = null)
    {
        using var response = await PostAsync(url, message, client);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("text/event-stream", response.Content.Headers.ContentType!.MediaType);
        var events = new List<Event>();
        await foreach (var item in ReadAsync(response, Token))
        {
            events.Add(item);
        }

        return events;
    }

    private async Task<List<Turn>> GetTurnsAsync(string url, HttpClient? client = null) =>
        (await (client ?? _client).GetFromJsonAsync<List<Turn>>(url, Token))!;

    private async Task<string?> ReadDetailAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>(Token)).GetProperty("detail").GetString();

    private sealed record Event(string Type, string? Text = null, Guid? TurnId = null, string? Message = null);

    private sealed record Turn(Guid Id, string Message, string Reply);
}
