using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class AssistantConversationTests(TestContext testContext)
{
    private const string TurnsUrl = "/api/assistant/turns";

    private const string ConversationsUrl = "/api/assistant/conversations";

    private ApiFactory _api = null!;
    private HttpClient _client = null!;

    private CancellationToken Token => testContext.CancellationToken;

    [TestInitialize]
    public async Task StartAsync()
    {
        _api = await ApiFactory.CreateAsync(Token);
        AssistantScenario.MoveTo(_api, AssistantScenario.Monday, 8);
        await SampleData.LoadAsync(_api, Token);
        _client = await SignInAsync("ana@example.com");
    }

    [TestCleanup]
    public async Task StopAsync() => await _api.DisposeAsync();

    [TestMethod]
    public async Task List_ShowsEarlierConversationsNewestFirst_WithoutTheCurrentOne()
    {
        await AskAsync("O que é crase?");
        await AskAsync("E antes de verbo?");
        await StartNewConversationAsync();
        await AskAsync("Como divido a semana?");
        await StartNewConversationAsync();
        await AskAsync("Conversa de agora");

        var conversations = await ListAsync();

        Assert.HasCount(2, conversations);
        Assert.AreEqual("Como divido a semana?", conversations[0].GetProperty("opening").GetString());
        Assert.AreEqual(1, conversations[0].GetProperty("messageCount").GetInt32());
        Assert.AreEqual("O que é crase?", conversations[1].GetProperty("opening").GetString());
        Assert.AreEqual(2, conversations[1].GetProperty("messageCount").GetInt32());
        Assert.AreEqual(
            new DateTimeOffset(2027, 3, 1, 11, 1, 0, TimeSpan.Zero),
            conversations[1].GetProperty("lastAskedAt").GetDateTimeOffset());
    }

    [TestMethod]
    public async Task List_ConversationWithoutAnyReply_IsLeftOut()
    {
        _api.Tutor.Failure = new HttpRequestException();
        await PostAsync("Sem resposta");
        _api.Tutor.Failure = null;
        await StartNewConversationAsync();

        Assert.IsEmpty(await ListAsync());
    }

    [TestMethod]
    public async Task Get_EarlierConversation_BringsItsTurnsInOrder()
    {
        await AskAsync("O que é crase?");
        await AskAsync("E antes de verbo?");
        await StartNewConversationAsync();
        await AskAsync("Outra conversa");
        await StartNewConversationAsync();
        var id = (await ListAsync())[1].GetProperty("id").GetGuid();

        var turns = await _client.GetFromJsonAsync<JsonElement[]>($"{ConversationsUrl}/{id}", Token);

        CollectionAssert.AreEqual(
            new[] { "O que é crase?", "E antes de verbo?" },
            turns!.Select(turn => turn.GetProperty("message").GetString()).ToArray());
        Assert.AreEqual("Certo.", turns![0].GetProperty("reply").GetString());
    }

    [TestMethod]
    public async Task AnotherPersonsConversation_IsNotFound()
    {
        await AskAsync("Segredo");
        await StartNewConversationAsync();
        var id = (await ListAsync())[0].GetProperty("id").GetGuid();
        var other = await SignInAsync("bia@example.com");

        var response = await other.GetAsync($"{ConversationsUrl}/{id}", Token);

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        Assert.IsEmpty((await other.GetFromJsonAsync<JsonElement[]>(ConversationsUrl, Token))!);
    }

    private async Task<HttpClient> SignInAsync(string email)
    {
        var client = await _api.CreateSignedInClientAsync(email, Token);
        await new AssistantScenario(_api, client, Token).ChooseAsync("court");
        return client;
    }

    private async Task<JsonElement[]> ListAsync() =>
        (await _client.GetFromJsonAsync<JsonElement[]>(ConversationsUrl, Token))!;

    private async Task StartNewConversationAsync()
    {
        (await _client.DeleteAsync(TurnsUrl, Token)).EnsureSuccessStatusCode();
        _api.Clock.Now += TimeSpan.FromMinutes(1);
    }

    private async Task AskAsync(string message)
    {
        _api.Tutor.Pieces = ["Certo."];
        Assert.Contains("\"done\"", await PostAsync(message));
    }

    private async Task<string> PostAsync(string message)
    {
        var response = await _client.PostAsJsonAsync(TurnsUrl, new { message }, Token);
        response.EnsureSuccessStatusCode();
        var events = await response.Content.ReadAsStringAsync(Token);
        _api.Clock.Now += TimeSpan.FromMinutes(1);
        return events;
    }
}
