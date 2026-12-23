using System.Net;
using System.Net.Http.Json;
using System.Net.ServerSentEvents;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Passway.Api.AiAccounts;
using Passway.Api.Tutor;
using Passway.Data.Entities;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class AssistantProposalTests(TestContext testContext)
{
    private const string Url = "/api/assistant/turns";

    private const string Email = "ana@example.com";

    private const string DayOff = "propose_day_off";

    private const string StudySession = "propose_study_session";

    private ApiFactory _api = null!;
    private HttpClient _client = null!;

    private CancellationToken Token => testContext.CancellationToken;

    [TestInitialize]
    public async Task StartAsync()
    {
        _api = await ApiFactory.CreateAsync(Token);
        AssistantScenario.MoveTo(_api, AssistantScenario.Monday, 8);
        await SampleData.LoadAsync(_api, [SampleData.Court, SampleData.Agency, SampleData.Council], [], Token);
        _client = await _api.CreateSignedInClientAsync(Email, Token);
        await new AssistantScenario(_api, _client, Token).ChooseAsync("court");
    }

    [TestCleanup]
    public async Task StopAsync() => await _api.DisposeAsync();

    [TestMethod]
    [DataRow("2027-03-01")]
    [DataRow("2027-03-03")]
    [DataRow("2028-02-29")]
    public async Task DayOff_RealDateFromTodayOn_IsProposedWithOnlyTheDate(string date)
    {
        var events = await ProposeAsync(DayOff, new { date });

        Assert.AreEqual(
            $$"""{"type":"proposal","kind":"DayOff","date":"{{date}}"}""", Assert.ContainsSingle(GetProposals(events)));
        Assert.Contains("Nada mudou ainda", _api.Tutor.ToolResults[^1]);
        Assert.IsTrue(events[^1].Contains("\"done\"", StringComparison.Ordinal));
        Assert.IsFalse(events.Exists(item => item.Contains("\"source\"", StringComparison.Ordinal)));
    }

    [TestMethod]
    [DataRow("crase", 40)]
    [DataRow("CRASE", 15)]
    [DataRow("questões de crase", 60)]
    public async Task StudySession_TopicOfTheNotices_IsProposedWithTheTopicAndTheMinutes(string topic, int minutes)
    {
        var events = await ProposeAsync(StudySession, new { topic, minutes });

        Assert.AreEqual(
            $$"""{"type":"proposal","kind":"StudySession","topicSlug":"crase","topicName":"Crase","minutes":{{minutes}}}""",
            Assert.ContainsSingle(GetProposals(events)));
    }

    [TestMethod]
    [DataRow("""{}""", "um dia que existe")]
    [DataRow("""{"date":"amanhã"}""", "um dia que existe")]
    [DataRow("""{"date":"2027-02-30"}""", "um dia que existe")]
    [DataRow("""{"date":"03/03/2027"}""", "um dia que existe")]
    [DataRow("""{"date":20270303}""", "um dia que existe")]
    [DataRow("""{"date":"2027-02-28"}""", "já passou")]
    public async Task DayOff_InvalidDate_ExplainsItAndSaysWhatDayItIs(string input, string expected)
    {
        var events = await ProposeAsync(DayOff, JsonSerializer.Deserialize<JsonElement>(input));

        Assert.IsEmpty(GetProposals(events));
        Assert.Contains(expected, _api.Tutor.ToolResults[^1]);
        Assert.Contains("\"today\":\"2027-03-01\"", _api.Tutor.ToolResults[^1]);
    }

    [TestMethod]
    [DataRow("""{"topic":"crase"}""", "15, 40 ou 60")]
    [DataRow("""{"topic":"crase","minutes":30}""", "15, 40 ou 60")]
    [DataRow("""{"topic":"crase","minutes":"40"}""", "15, 40 ou 60")]
    [DataRow("""{"minutes":40}""", "Informe em topic")]
    [DataRow("""{"topic":"crimes","minutes":40}""", "não está nos editais da pessoa")]
    [DataRow("""{"topic":"Língua Portuguesa","minutes":40}""", "\"topics\":[\"Crase\",\"Sintaxe\"]")]
    public async Task StudySession_InvalidInput_ExplainsIt(string input, string expected)
    {
        var events = await ProposeAsync(StudySession, JsonSerializer.Deserialize<JsonElement>(input));

        Assert.IsEmpty(GetProposals(events));
        Assert.Contains(expected, _api.Tutor.ToolResults[^1]);
    }

    [TestMethod]
    public async Task Proposals_ChangeNothingAndAreNotKeptInTheConversation()
    {
        await new AssistantScenario(_api, _client, Token).PlanWeekAsync();
        var before = await ReadPlanAsync();
        _api.Tutor.ToolCalls =
        [
            new(DayOff, new { date = "2027-03-01" }),
            new(StudySession, new { topic = "crase", minutes = 15 }),
        ];

        Assert.HasCount(2, GetProposals(await AskAsync()));

        Assert.AreEqual(before, await ReadPlanAsync());
        var turns = await _client.GetStringAsync(Url, Token);
        Assert.DoesNotContain("proposal", turns);
        Assert.DoesNotContain("2027-03-01", turns);
    }

    [TestMethod]
    public async Task Proposals_Repeated_ComeOnce()
    {
        var call = new FakeTutorModel.ToolCall(DayOff, new { date = "2027-03-01" });
        _api.Tutor.ToolCalls = [call, call];

        Assert.ContainsSingle(GetProposals(await AskAsync()));
    }

    [TestMethod]
    public async Task Proposals_ReplyFailed_AreNotOffered()
    {
        _api.Tutor.Failure = new HttpRequestException("falhou");

        var events = await ProposeAsync(DayOff, new { date = "2027-03-01" });

        Assert.IsEmpty(GetProposals(events));
        Assert.Contains("\"failed\"", events[^1]);
    }

    [TestMethod]
    [DataRow("Quero folga hoje", 1)]
    [DataRow(" quero folga hoje ", 1)]
    [DataRow("Como está minha semana?", 0)]
    public async Task SampleModel_FixedPhrase_ProposesADayOffForToday(string message, int proposals)
    {
        await using var api = _api.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.Add(services.First(service => service.ServiceType == typeof(ITutorModel)))));
        var client = api.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        var token = await _api.RequestTokenAsync(client, Email, Token);
        (await client.PostAsJsonAsync("/api/auth/magic-link/verify", new { token }, Token)).EnsureSuccessStatusCode();

        var offered = GetProposals(await AskAsync(client, message));

        Assert.HasCount(proposals, offered);
        Assert.IsTrue(offered.All(item => item == """{"type":"proposal","kind":"DayOff","date":"2027-03-01"}"""));
    }

    [TestMethod]
    [DataRow(AiProvider.Claude)]
    [DataRow(AiProvider.ChatGpt)]
    public async Task SubscriptionModel_ProposesThroughTheMcpLookups(AiProvider provider)
    {
        await using var subscriptions = await ApiFactory.CreateAsync(Token, usesSubscriptions: true);
        AssistantScenario.MoveTo(subscriptions, AssistantScenario.Monday, 8);
        await SampleData.LoadAsync(subscriptions, Token);
        await using var api = subscriptions.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddKeyedSingleton<ITutorModel>(provider, (scope, _) => new McpTutorModel(
                scope.GetRequiredService<TutorToolSessions>(),
                ((TestServer)scope.GetRequiredService<IServer>()).CreateClient,
                StudySession,
                new { topic = "atos", minutes = 15 }))));
        var client = api.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        var token = await subscriptions.RequestTokenAsync(client, Email, Token);
        (await client.PostAsJsonAsync("/api/auth/magic-link/verify", new { token }, Token)).EnsureSuccessStatusCode();
        await new AssistantScenario(subscriptions, client, Token).ChooseAsync("court");
        (await client.PutAsJsonAsync("/api/ai-accounts/selected", new { provider = $"{provider}" }, Token))
            .EnsureSuccessStatusCode();

        Assert.AreEqual(
            """{"type":"proposal","kind":"StudySession","topicSlug":"atos","topicName":"Atos administrativos","minutes":15}""",
            Assert.ContainsSingle(GetProposals(await AskAsync(client))));
    }

    private static List<string> GetProposals(List<string> events) =>
        events.FindAll(item => item.StartsWith("""{"type":"proposal""", StringComparison.Ordinal));

    private Task<List<string>> ProposeAsync(string tool, object input)
    {
        _api.Tutor.ToolCalls = [new(tool, input)];
        return AskAsync();
    }

    private async Task<List<string>> AskAsync(HttpClient? client = null, string message = "Me ajude com o plano")
    {
        var response = await (client ?? _client).PostAsJsonAsync(Url, new { message }, Token);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var events = new List<string>();
        await using var stream = await response.Content.ReadAsStreamAsync(Token);
        await foreach (var item in SseParser.Create(stream).EnumerateAsync(Token))
        {
            events.Add(item.Data);
        }

        return events;
    }

    private async Task<string> ReadPlanAsync()
    {
        await using var db = _api.CreateContext();
        var ids = await db.StudySessions.OrderBy(session => session.Id).Select(session => session.Id).ToListAsync(Token);
        return $"{await db.StudyRestrictions.CountAsync(Token)} {string.Join(',', ids)}";
    }
}
