using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class AssistantRadarTests(TestContext testContext)
{
    private const string Tool = "find_contests";

    private const string Page = "https://noticias.example.com/concurso";

    private ApiFactory _api = null!;
    private HttpClient _client = null!;

    private CancellationToken Token => testContext.CancellationToken;

    private int SearchCount => _api.Tutor.Prompts.Count(prompt => prompt.CanSearchWeb);

    [TestInitialize]
    public async Task StartAsync()
    {
        _api = await ApiFactory.CreateAsync(Token);
        AssistantScenario.MoveTo(_api, AssistantScenario.Monday, 8);
        await SampleData.LoadAsync(_api, Token);
        _client = await _api.CreateSignedInClientAsync("ana@example.com", Token);
        await new AssistantScenario(_api, _client, Token).ChooseAsync("court");
        _api.Tutor.FoundPages = [Page];
        _api.Tutor.SearchReply =
            $$"""{"contests":[{"name":"Técnico","organization":"Órgão de exemplo","region":"CE","status":"Open","registrationEndsOn":"2027-03-20","sourceUrl":"{{Page}}"}]}""";
    }

    [TestCleanup]
    public async Task StopAsync() => await _api.DisposeAsync();

    [TestMethod]
    public async Task FindContests_NothingSaved_SearchesAndSavesInTheRadar()
    {
        var answer = await FindAsync(new { region = "ce", area = "courts" });

        var contest = Assert.ContainsSingle(answer.GetProperty("contests").EnumerateArray());
        Assert.AreEqual("Técnico", contest.GetProperty("name").GetString());
        Assert.AreEqual("2027-03-20", contest.GetProperty("registrationEndsOn").GetString());
        Assert.AreEqual(Page, contest.GetProperty("sourceUrl").GetString());
        Assert.IsFalse(contest.GetProperty("isSourceOfficial").GetBoolean());
        Assert.IsFalse(contest.TryGetProperty("board", out _));
        var radar = await _client.GetFromJsonAsync<JsonElement>("/api/radar?region=CE&area=Courts", Token);
        Assert.AreEqual(1, radar.GetProperty("contests").GetArrayLength());
    }

    [TestMethod]
    public async Task FindContests_TheSearchNeverSeesTheConversationNorThePerson()
    {
        await FindAsync(new { region = "CE" }, "Sou a Ana, que concursos tem?");

        var search = _api.Tutor.Prompts.Single(prompt => prompt.CanSearchWeb);
        Assert.IsEmpty(search.Tools);
        Assert.IsEmpty(search.History);
        Assert.IsNull(search.QuestionContext);
        Assert.AreEqual(
            "Hoje é 2027-03-01. Local: estado de sigla CE, além de concursos nacionais. Área: qualquer uma.",
            search.Message);
    }

    [TestMethod]
    public async Task FindContests_TheConversationItselfCannotSearchTheWeb()
    {
        await FindAsync(new { });

        var conversation = _api.Tutor.Prompts.First();
        Assert.IsFalse(conversation.CanSearchWeb);
        Assert.IsNotEmpty(conversation.Tools);
    }

    [TestMethod]
    [DataRow(23, 1)]
    [DataRow(25, 2)]
    public async Task FindContests_AskedAgain_SearchesOnlyAfterADay(int hoursLater, int expectedSearches)
    {
        await FindAsync(new { region = "CE" });
        _api.Clock.Now = _api.Clock.Now.AddHours(hoursLater);

        await FindAsync(new { region = "CE" });

        Assert.AreEqual(expectedSearches, SearchCount);
    }

    [TestMethod]
    [DataRow("""{"region":"Marte"}""", "Esse local não existe")]
    [DataRow("""{"region":"99"}""", "Esse local não existe")]
    [DataRow("""{"region":"1"}""", "Esse local não existe")]
    [DataRow("""{"region":"SP, RJ"}""", "Esse local não existe")]
    [DataRow("""{"area":"Receitas"}""", "Essa área não existe")]
    public async Task FindContests_UnknownFilter_ExplainsWithoutSearching(string input, string expected)
    {
        var answer = await FindAsync(JsonSerializer.Deserialize<JsonElement>(input));

        Assert.Contains(expected, answer.GetProperty("message").GetString()!);
        Assert.AreEqual(0, SearchCount);
    }

    [TestMethod]
    public async Task FindContests_NothingFound_SaysSo()
    {
        _api.Tutor.SearchReply = """{"contests":[]}""";

        var answer = await FindAsync(new { });

        Assert.Contains("não encontrou nenhum concurso", answer.GetProperty("message").GetString()!);
    }

    [TestMethod]
    public async Task FindContests_DismissedContest_IsLeftOut()
    {
        await FindAsync(new { region = "CE" });
        var radar = await _client.GetFromJsonAsync<JsonElement>("/api/radar", Token);
        var id = radar.GetProperty("contests")[0].GetProperty("id").GetGuid();
        var decision = await _client.PutAsJsonAsync(
            $"/api/radar/contests/{id}/decision",
            new { decision = "Dismissed" },
            Token);
        decision.EnsureSuccessStatusCode();

        var answer = await FindAsync(new { region = "CE" });

        Assert.Contains("não encontrou nenhum concurso", answer.GetProperty("message").GetString()!);
    }

    [TestMethod]
    public async Task FindContests_SearchFails_ExplainsAndTheReplyGoesOn()
    {
        _api.Tutor.SearchReply = "Não consegui.";

        var answer = await FindAsync(new { });

        Assert.Contains("A busca parou no meio", answer.GetProperty("message").GetString()!);
        await using var db = _api.CreateContext();
        var turn = await db.TutorTurns.SingleAsync(Token);
        Assert.IsNotNull(turn.Reply);
        Assert.AreEqual("Radar", $"{Assert.ContainsSingle(turn.Sources)}");
    }

    private async Task<JsonElement> FindAsync(object input, string message = "Quais concursos estão abertos?")
    {
        _api.Tutor.ToolCalls = [new FakeTutorModel.ToolCall(Tool, input)];
        var response = await _client.PostAsJsonAsync("/api/assistant/turns", new { message }, Token);
        response.EnsureSuccessStatusCode();
        Assert.Contains("\"done\"", await response.Content.ReadAsStringAsync(Token));
        return JsonSerializer.Deserialize<JsonElement>(_api.Tutor.ToolResults[^1]);
    }
}
