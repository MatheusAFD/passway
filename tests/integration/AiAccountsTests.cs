using System.Data.Common;
using System.Net;
using System.Net.Http.Json;
using System.Net.ServerSentEvents;
using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Passway.Api.AiAccounts;
using Passway.Api.Tutor;
using Passway.Data;
using Passway.Data.Entities;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class AiAccountsTests(TestContext testContext)
{
    private const string Url = "/api/ai-accounts";

    private const string SelectedUrl = $"{Url}/selected";

    private const string TurnsUrl = "/api/assistant/turns";

    private ApiFactory _api = null!;
    private HttpClient _client = null!;

    private CancellationToken Token => testContext.CancellationToken;

    [TestInitialize]
    public async Task StartAsync()
    {
        _api = await ApiFactory.CreateAsync(Token, usesSubscriptions: true);
        await SampleData.LoadAsync(_api, Token);
        _client = await SignInAsync("ana@example.com");
    }

    [TestCleanup]
    public async Task StopAsync() => await _api.DisposeAsync();

    [TestMethod]
    public async Task Get_FeatureOff_SaysSoWithoutAccounts()
    {
        await using var api = await ApiFactory.CreateAsync(Token);
        var client = await api.CreateSignedInClientAsync("ana@example.com", Token);

        var accounts = await GetAsync(client);

        Assert.IsFalse(accounts.IsEnabled);
        Assert.IsNull(accounts.Selected);
        Assert.IsEmpty(accounts.Accounts);
    }

    [TestMethod]
    public async Task Select_FeatureOff_Returns409()
    {
        await using var api = await ApiFactory.CreateAsync(Token);
        var client = await api.CreateSignedInClientAsync("ana@example.com", Token);

        var response = await SelectAsync(client, "Claude");

        Assert.AreEqual(HttpStatusCode.Conflict, response.StatusCode);
        Assert.AreEqual("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [TestMethod]
    public async Task Get_BeforeChoosing_ShowsTheStateOfEachAccount()
    {
        _api.Accounts[AiProvider.ChatGpt].Status = AiAccountStatus.SignedOut;

        var accounts = await GetAsync(_client);

        Assert.IsTrue(accounts.IsEnabled);
        Assert.IsNull(accounts.Selected);
        CollectionAssert.AreEqual(
            new Account[] { new("Claude", "Connected"), new("ChatGpt", "SignedOut") },
            accounts.Accounts);
    }

    [TestMethod]
    public async Task Select_KeepsTheChoiceOfEachPerson()
    {
        var other = await SignInAsync("bia@example.com");

        await ChooseAsync(_client, "Claude");
        await ChooseAsync(_client, "ChatGpt");
        await ChooseAsync(other, "Claude");

        Assert.AreEqual("ChatGpt", (await GetAsync(_client)).Selected);
        Assert.AreEqual("Claude", (await GetAsync(other)).Selected);
    }

    [TestMethod]
    [DataRow("""{"provider":"Gemini"}""")]
    [DataRow("""{"provider":99}""")]
    [DataRow("""{"provider":null}""")]
    [DataRow("{}")]
    public async Task Select_InvalidProvider_Returns400(string body)
    {
        using var content = new StringContent(body, mediaType: new("application/json"));

        var response = await _client.PutAsync(SelectedUrl, content, Token);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.IsNull((await GetAsync(_client)).Selected);
    }

    [TestMethod]
    [DataRow(AiProvider.Claude, AiProvider.ChatGpt)]
    [DataRow(AiProvider.ChatGpt, AiProvider.Claude)]
    public async Task Ask_AnswersWithTheChosenAccountOnly(AiProvider chosen, AiProvider other)
    {
        await ChooseAsync(_client, $"{chosen}");

        var events = await AskAsync();

        Assert.AreEqual("done", events[^1].Type);
        var prompt = Assert.ContainsSingle(_api.SubscriptionTutors[chosen].Prompts);
        Assert.AreEqual(chosen, prompt.Provider);
        Assert.HasCount(8, prompt.Tools);
        Assert.Contains("get_past_conversations", prompt.Tools.Select(tool => tool.Name));
        Assert.IsEmpty(_api.SubscriptionTutors[other].Prompts);
    }

    [TestMethod]
    public async Task Ask_WithoutAChoice_SaysToChooseAndCallsNobody()
    {
        await ChooseAsync(await SignInAsync("bia@example.com"), "Claude");

        var events = await AskAsync();

        AssertFailed("Escolha qual IA vai responder em \"Conectar IA\" e tente de novo.", events);
        AssertNobodyWasCalled();
    }

    [TestMethod]
    [DataRow(AiAccountStatus.NotInstalled)]
    [DataRow(AiAccountStatus.SignedOut)]
    [DataRow(AiAccountStatus.NotSubscription)]
    public async Task Ask_ChosenAccountNotConnected_SaysSoWithoutFallingBack(AiAccountStatus status)
    {
        await ChooseAsync(_client, "Claude");
        _api.Accounts[AiProvider.Claude].Status = status;

        var events = await AskAsync();

        AssertFailed(
            "A IA escolhida não está conectada. Abra \"Conectar IA\", veja o que falta e tente de novo.",
            events);
        AssertNobodyWasCalled();
    }

    [TestMethod]
    public async Task Ask_ProgramRemovedAfterTheCheck_SaysTheAccountIsNotConnected()
    {
        await ChooseAsync(_client, "Claude");
        _api.SubscriptionTutors[AiProvider.Claude].Pieces = [];
        _api.SubscriptionTutors[AiProvider.Claude].Failure = new CommandNotInstalledException("claude");

        var events = await AskAsync();

        AssertFailed(
            "A IA escolhida não está conectada. Abra \"Conectar IA\", veja o que falta e tente de novo.",
            events);
    }

    [TestMethod]
    public async Task Ask_TheChoiceCannotBeRead_EndsInAFailureAndCallsNobody()
    {
        await using var api = _api.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.ConfigureDbContext<AppDbContext>(options => options.AddInterceptors(new BrokenChoice()))));
        var client = api.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        var token = await _api.RequestTokenAsync(client, "ana@example.com", Token);
        await client.PostAsJsonAsync("/api/auth/magic-link/verify", new { token }, Token);

        var events = await AskAsync(client);

        AssertFailed("A explicação parou no meio. Tente de novo.", events);
        AssertNobodyWasCalled();
    }

    [TestMethod]
    public async Task Ask_PlanReachedItsLimit_SaysSoWithoutFallingBack()
    {
        await ChooseAsync(_client, "Claude");
        _api.SubscriptionTutors[AiProvider.Claude].Pieces = [];
        _api.SubscriptionTutors[AiProvider.Claude].Failure = new TutorModelException(TutorFailure.UsageLimit);

        var events = await AskAsync();

        AssertFailed(
            "Seu plano chegou ao limite de uso. Espere ele renovar ou troque de IA em \"Conectar IA\".",
            events);
        Assert.HasCount(1, _api.SubscriptionTutors[AiProvider.Claude].Prompts);
        Assert.IsEmpty(_api.SubscriptionTutors[AiProvider.ChatGpt].Prompts);
        Assert.IsEmpty(_api.Tutor.Prompts);
    }

    private static void AssertFailed(string message, IReadOnlyList<Event> events)
    {
        var failed = Assert.ContainsSingle(events);
        Assert.AreEqual("failed", failed.Type);
        Assert.AreEqual(message, failed.Message);
    }

    private void AssertNobodyWasCalled()
    {
        Assert.IsEmpty(_api.Tutor.Prompts);
        Assert.IsEmpty(_api.SubscriptionTutors.Values.SelectMany(tutor => tutor.Prompts));
    }

    private async Task<HttpClient> SignInAsync(string email)
    {
        var client = await _api.CreateSignedInClientAsync(email, Token);
        var response = await client.PutAsJsonAsync("/api/study-goal", new { examNoticeSlug = "court" }, Token);
        response.EnsureSuccessStatusCode();
        return client;
    }

    private async Task<AiAccounts> GetAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<AiAccounts>(Url, Token))!;

    private Task<HttpResponseMessage> SelectAsync(HttpClient client, string provider) =>
        client.PutAsJsonAsync(SelectedUrl, new { provider }, Token);

    private async Task ChooseAsync(HttpClient client, string provider) =>
        Assert.AreEqual(HttpStatusCode.NoContent, (await SelectAsync(client, provider)).StatusCode);

    private async Task<IReadOnlyList<Event>> AskAsync(HttpClient? client = null)
    {
        var response = await (client ?? _client).PostAsJsonAsync(TurnsUrl, new { message = "Onde estou pior?" }, Token);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(Token);
        return await SseParser
            .Create(stream, (_, data) => JsonSerializer.Deserialize<Event>(data, JsonSerializerOptions.Web)!)
            .EnumerateAsync(Token)
            .Select(item => item.Data)
            .ToListAsync(Token);
    }

    private sealed class BrokenChoice : DbCommandInterceptor
    {
        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default) =>
            command.CommandText.StartsWith("SELECT u.\"AiProvider\"", StringComparison.Ordinal)
                ? throw new InvalidOperationException("The database is down.")
                : new(result);
    }

    private sealed record AiAccounts(bool IsEnabled, string? Selected, List<Account> Accounts);

    private sealed record Account(string Provider, string Status);

    private sealed record Event(string Type, string? Message);
}
