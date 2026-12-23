using System.Net.Http.Json;
using System.Text.Json;
using Passway.Domain.Exams;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class PastConversationsTests(TestContext testContext)
{
    private const string Tool = "get_past_conversations";

    private const string AssistantUrl = "/api/assistant/turns";

    private static readonly ExamFile Exam = new(
        "exam",
        "FGV",
        "STM",
        "Técnico",
        2026,
        "https://example.com/e.pdf",
        [],
        [CreateQuestion(1, "crase", "Item um"), CreateQuestion(2, "atos", "Item dois")]);

    private ApiFactory _api = null!;
    private HttpClient _client = null!;
    private AssistantScenario _scenario = null!;

    private CancellationToken Token => testContext.CancellationToken;

    [TestInitialize]
    public async Task StartAsync()
    {
        _api = await ApiFactory.CreateAsync(Token);
        AssistantScenario.MoveTo(_api, AssistantScenario.Monday, 8);
        await SampleData.LoadAsync(_api, Token, Exam);
        _client = await SignInAsync("ana@example.com");
        _scenario = new AssistantScenario(_api, _client, Token);
    }

    [TestCleanup]
    public async Task StopAsync() => await _api.DisposeAsync();

    [TestMethod]
    [DataRow(null)]
    [DataRow("crase")]
    public async Task NothingBefore_SaysItIsTheFirstConversation(string? search)
    {
        var result = await LookUpAsync(new { search });

        Assert.Contains("Esta é a primeira conversa", result.GetProperty("message").GetString()!);
    }

    [TestMethod]
    public async Task WithoutSearch_CountsEachConversationAndEachMessage()
    {
        await AskAsync("O que é crase?");
        await AskAsync("E antes de verbo?");
        await StartNewConversationAsync();
        MoveToDay(1);
        await AskAsync("Como divido a semana?");
        await StartNewConversationAsync();
        MoveToDay(2);
        await AskAboutQuestionAsync("Item um", "Por que errei?");
        await AskAboutQuestionAsync("Item dois", "E este?");
        MoveToDay(3);
        await AskAsync("Bom dia");

        var result = await LookUpAsync();

        Assert.AreEqual("2027-03-04", result.GetProperty("today").GetString());
        Assert.AreEqual(5, result.GetProperty("totalConversations").GetInt32());
        Assert.AreEqual(4, result.GetProperty("earlierConversations").GetInt32());
        Assert.AreEqual(7, result.GetProperty("messagesFromPerson").GetInt32());
        Assert.AreEqual("2027-03-01", result.GetProperty("firstConversationOn").GetString());
        Assert.AreEqual(2, result.GetProperty("currentConversation").GetProperty("messagesFromPerson").GetInt32());
        Assert.Contains("incluem a conversa atual", result.GetProperty("counting").GetString()!);
        CollectionAssert.AreEqual(
            new[]
            {
                "2027-03-03 1 E este?",
                "2027-03-03 1 Por que errei?",
                "2027-03-02 1 Como divido a semana?",
                "2027-03-01 2 O que é crase?",
            },
            Describe(result));
    }

    [TestMethod]
    public async Task WithoutSearch_NamesTheSubjectOfAConversationAboutAQuestion()
    {
        await AskAsync("Bom dia");
        await StartNewConversationAsync();
        await AskAboutQuestionAsync("Item um", "Por que errei?");

        var conversations = (await LookUpAsync()).GetProperty("conversations");

        Assert.AreEqual("Língua Portuguesa", conversations[0].GetProperty("questionSubject").GetString());
        Assert.AreEqual("Crase", conversations[0].GetProperty("questionTopic").GetString());
        Assert.IsFalse(conversations[1].TryGetProperty("questionSubject", out _));
    }

    [TestMethod]
    public async Task WithoutSearch_MessagesAboutOneQuestion_AreOneConversation()
    {
        await AskAboutQuestionAsync("Item um", "Por que errei?");
        MoveToDay(4);
        await AskAboutQuestionAsync("Item um", "Explique de novo");

        var result = await LookUpAsync();

        Assert.AreEqual(1, result.GetProperty("earlierConversations").GetInt32());
        var conversation = Assert.ContainsSingle(result.GetProperty("conversations").EnumerateArray());
        Assert.AreEqual("2027-03-01", conversation.GetProperty("startedOn").GetString());
        Assert.AreEqual("2027-03-05", conversation.GetProperty("lastMessageOn").GetString());
        Assert.AreEqual(2, conversation.GetProperty("messagesFromPerson").GetInt32());
    }

    [TestMethod]
    public async Task MessageWithoutReply_IsNeitherCountedNorShown()
    {
        await AskAsync("O que é crase?");
        await FailAsync("Crase sem resposta");
        await StartNewConversationAsync();
        await FailAsync("Crase outra vez");
        await StartNewConversationAsync();

        var overview = await LookUpAsync();
        var found = await LookUpAsync(new { search = "crase" });

        Assert.AreEqual(1, overview.GetProperty("earlierConversations").GetInt32());
        Assert.AreEqual(2, overview.GetProperty("messagesFromPerson").GetInt32());
        Assert.AreEqual("O que é crase?", Assert.ContainsSingle(GetMessages(found)));
    }

    [TestMethod]
    public async Task WithoutSearch_ManyConversations_ShowsTheNextOnesWithSkip()
    {
        for (var number = 1; number <= 12; number++)
        {
            await AskAsync($"Conversa {number}");
            await StartNewConversationAsync();
        }

        var first = await LookUpAsync();
        var next = await LookUpAsync(new { skip = 10 });

        Assert.AreEqual(12, first.GetProperty("earlierConversations").GetInt32());
        Assert.AreEqual(10, first.GetProperty("conversations").GetArrayLength());
        Assert.AreEqual(12, next.GetProperty("earlierConversations").GetInt32());
        CollectionAssert.AreEqual(
            new[] { "2027-03-01 1 Conversa 2", "2027-03-01 1 Conversa 1" },
            Describe(next));
    }

    [TestMethod]
    public async Task WithoutSearch_LongFirstMessage_IsCut()
    {
        await AskAsync(new string('a', 900));
        await StartNewConversationAsync();

        var conversation = (await LookUpAsync()).GetProperty("conversations")[0];

        Assert.AreEqual($"{new string('a', 200)}…", conversation.GetProperty("startedWith").GetString());
    }

    [TestMethod]
    public async Task ConversationLateAtNight_HasTheDateOfSaoPaulo()
    {
        AssistantScenario.MoveTo(_api, AssistantScenario.Monday, 23);
        await AskAsync("O que é crase?");
        await StartNewConversationAsync();

        var overview = await LookUpAsync();
        var found = await LookUpAsync(new { search = "crase" });

        Assert.AreEqual("2027-03-01", overview.GetProperty("firstConversationOn").GetString());
        Assert.AreEqual("2027-03-01", found.GetProperty("exchanges")[0].GetProperty("date").GetString());
    }

    [TestMethod]
    [DataRow("VIRGULA")]
    [DataRow("vírgula")]
    [DataRow("  Vi\u0301rgula? ")]
    [DataRow("sujeito")]
    [DataRow("SEPARACAO")]
    [DataRow("verbo vírgula")]
    public async Task Search_IgnoresCaseAccentsAndTheOrderOfWords(string search)
    {
        await AskAsync("Quando uso a Vírgula?", "Nunca há separação entre o SUJEITO e o verbo.");
        await AskAsync("E a crase?", "Antes de palavra feminina.");
        await StartNewConversationAsync();

        var result = await LookUpAsync(new { search });

        Assert.AreEqual(1, result.GetProperty("total").GetInt32());
        var exchange = Assert.ContainsSingle(result.GetProperty("exchanges").EnumerateArray());
        Assert.AreEqual("2027-03-01", exchange.GetProperty("date").GetString());
        Assert.AreEqual("Quando uso a Vírgula?", exchange.GetProperty("message").GetString());
        Assert.AreEqual(
            "Nunca há separação entre o SUJEITO e o verbo.",
            exchange.GetProperty("reply").GetString());
        Assert.IsFalse(exchange.GetProperty("isReplyCut").GetBoolean());
        Assert.IsFalse(exchange.GetProperty("isCurrentConversation").GetBoolean());
    }

    [TestMethod]
    [DataRow("crase")]
    [DataRow("lingua portuguesa")]
    public async Task Search_FindsAConversationByTheSubjectOfItsQuestion(string search)
    {
        await AskAboutQuestionAsync("Item um", "Por que errei?");
        await AskAboutQuestionAsync("Item dois", "Por que errei este?");

        var result = await LookUpAsync(new { search });

        var exchange = Assert.ContainsSingle(result.GetProperty("exchanges").EnumerateArray());
        Assert.AreEqual("Por que errei?", exchange.GetProperty("message").GetString());
        Assert.AreEqual("Crase", exchange.GetProperty("questionTopic").GetString());
    }

    [TestMethod]
    public async Task Search_ManyMatches_BringsTheNewestFirstAndTheNextOnesWithSkip()
    {
        for (var number = 1; number <= 7; number++)
        {
            await AskAsync($"Crase {number}");
        }

        var first = await LookUpAsync(new { search = "crase" });
        await StartNewConversationAsync();
        var next = await LookUpAsync(new { search = "crase", skip = 5 });

        Assert.AreEqual(7, first.GetProperty("total").GetInt32());
        CollectionAssert.AreEqual(
            new[] { "Crase 7", "Crase 6", "Crase 5", "Crase 4", "Crase 3" },
            GetMessages(first));
        Assert.IsTrue(first.GetProperty("exchanges")[0].GetProperty("isCurrentConversation").GetBoolean());
        Assert.AreEqual(7, next.GetProperty("total").GetInt32());
        CollectionAssert.AreEqual(new[] { "Crase 2", "Crase 1" }, GetMessages(next));
    }

    [TestMethod]
    public async Task Search_LongReply_IsCutAndSaysSo()
    {
        await AskAsync("O que é crase?", $"{new string('a', 1499)}😀 fim");
        await StartNewConversationAsync();

        var exchange = (await LookUpAsync(new { search = "crase" })).GetProperty("exchanges")[0];

        Assert.AreEqual($"{new string('a', 1499)}…", exchange.GetProperty("reply").GetString());
        Assert.IsTrue(exchange.GetProperty("isReplyCut").GetBoolean());
    }

    [TestMethod]
    public async Task Search_NothingFound_SuggestsAnotherWord()
    {
        await AskAsync("O que é crase?");

        var result = await LookUpAsync(new { search = "licitação" });

        Assert.Contains("Nenhuma conversa tem essas palavras", result.GetProperty("message").GetString()!);
    }

    [TestMethod]
    [DataRow("%")]
    [DataRow("' OR 1=1 --")]
    public async Task Search_Symbols_AreNotPartOfTheQuery(string search)
    {
        await AskAsync("O que é crase?");
        await StartNewConversationAsync();

        var result = await LookUpAsync(new { search });

        Assert.IsFalse(result.TryGetProperty("exchanges", out _));
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("crase")]
    public async Task AnotherPersonsConversations_AreNeverSeen(string? search)
    {
        await AskAsync("Segredo sobre crase");
        await StartNewConversationAsync();
        await AskAboutQuestionAsync("Item um", "Outro segredo");
        var other = await SignInAsync("bia@example.com");

        var result = await LookUpAsync(new { search }, other);

        Assert.Contains("Esta é a primeira conversa", result.GetProperty("message").GetString()!);
        Assert.DoesNotContain("egredo", result.GetRawText());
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

    private static string[] Describe(JsonElement overview) =>
    [
        .. overview.GetProperty("conversations").EnumerateArray().Select(conversation => string.Join(
            ' ',
            conversation.GetProperty("lastMessageOn"),
            conversation.GetProperty("messagesFromPerson"),
            conversation.GetProperty("startedWith"))),
    ];

    private static string?[] GetMessages(JsonElement found) =>
    [
        .. found.GetProperty("exchanges").EnumerateArray()
            .Select(exchange => exchange.GetProperty("message").GetString()),
    ];

    private void MoveToDay(int daysLater) =>
        AssistantScenario.MoveTo(_api, AssistantScenario.Monday.AddDays(daysLater), 8);

    private async Task<HttpClient> SignInAsync(string email)
    {
        var client = await _api.CreateSignedInClientAsync(email, Token);
        await new AssistantScenario(_api, client, Token).ChooseAsync("court");
        return client;
    }

    private async Task StartNewConversationAsync()
    {
        (await _client.DeleteAsync(AssistantUrl, Token)).EnsureSuccessStatusCode();
        _api.Clock.Now += TimeSpan.FromMinutes(1);
    }

    private async Task AskAboutQuestionAsync(string statement, string message)
    {
        var questionId = await _scenario.AnswerAsync(statement, "E");
        Assert.Contains("\"done\"", await PostAsync(message, $"/api/practice/questions/{questionId}/tutor-turns"));
    }

    private async Task AskAsync(string message, string reply = "Certo.")
    {
        _api.Tutor.Pieces = [reply];
        Assert.Contains("\"done\"", await PostAsync(message));
    }

    private async Task FailAsync(string message)
    {
        _api.Tutor.Failure = new HttpRequestException();
        Assert.Contains("\"failed\"", await PostAsync(message));
        _api.Tutor.Failure = null;
    }

    private async Task<JsonElement> LookUpAsync(object? input = null, HttpClient? client = null)
    {
        _api.Tutor.ToolCalls = [new(Tool, input)];
        var events = await PostAsync("Quantas conversas tivemos?", client: client);
        _api.Tutor.ToolCalls = [];
        Assert.Contains("\"source\":\"Conversations\"", events);
        Assert.Contains("\"done\"", events);
        return JsonSerializer.Deserialize<JsonElement>(_api.Tutor.ToolResults[^1]);
    }

    private async Task<string> PostAsync(string message, string url = AssistantUrl, HttpClient? client = null)
    {
        var response = await (client ?? _client).PostAsJsonAsync(url, new { message }, Token);
        response.EnsureSuccessStatusCode();
        var events = await response.Content.ReadAsStringAsync(Token);
        _api.Clock.Now += TimeSpan.FromMinutes(1);
        return events;
    }
}
