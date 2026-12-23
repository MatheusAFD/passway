using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Passway.Api.AiAccounts;
using Passway.Api.Tutor;
using Passway.Data.Entities;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class TutorToolEndpointTests(TestContext testContext)
{
    private const string Url = "/mcp/tutor";

    private const string Ping = """{"jsonrpc":"2.0","id":1,"method":"ping"}""";

    private const string CallProgress =
        """{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"get_progress","arguments":{"topic":"crase"}}}""";

    private ApiFactory _api = null!;
    private HttpClient _client = null!;

    private CancellationToken Token => testContext.CancellationToken;

    [TestInitialize]
    public async Task StartAsync()
    {
        _api = await ApiFactory.CreateAsync(Token, usesSubscriptions: true);
        _client = _api.CreateBrowser();
    }

    [TestCleanup]
    public async Task StopAsync() => await _api.DisposeAsync();

    [TestMethod]
    [DataRow("2025-06-18", "2025-06-18")]
    [DataRow("2025-11-25", "2025-11-25")]
    [DataRow("2026-07-28", "2025-11-25")]
    [DataRow("1.0", "2025-11-25")]
    public async Task Initialize_AgreesOnAVersion(string asked, string expected)
    {
        await using var session = Open();

        var result = await GetResultAsync(
            session,
            $$"""{"jsonrpc":"2.0","id":"a","method":"initialize","params":{"protocolVersion":"{{asked}}"} }""");

        Assert.AreEqual(expected, result.GetProperty("protocolVersion").GetString());
        Assert.AreEqual(JsonValueKind.Object, result.GetProperty("capabilities").GetProperty("tools").ValueKind);
        Assert.AreEqual(TutorToolSession.ServerName, result.GetProperty("serverInfo").GetProperty("name").GetString());
    }

    [TestMethod]
    [DataRow("7")]
    [DataRow("\"seven\"")]
    public async Task Ping_AnswersWithTheSameId(string id)
    {
        await using var session = Open();

        var response = await SendAsync(session.Token, $$"""{"jsonrpc":"2.0","id":{{id}},"method":"ping"}""");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.AreEqual(
            $$$"""{"jsonrpc":"2.0","id":{{{id}}},"result":{}}""",
            await response.Content.ReadAsStringAsync(Token));
    }

    [TestMethod]
    [DataRow("""{"jsonrpc":"2.0","method":"notifications/initialized"}""")]
    [DataRow("""{"jsonrpc":"2.0","id":1,"result":{}}""")]
    public async Task MessageWithoutAQuestion_Returns202WithoutBody(string message)
    {
        await using var session = Open();

        var response = await SendAsync(session.Token, message);

        Assert.AreEqual(HttpStatusCode.Accepted, response.StatusCode);
        Assert.IsEmpty(await response.Content.ReadAsStringAsync(Token));
    }

    [TestMethod]
    [DataRow("resources/list")]
    [DataRow("server/discover")]
    public async Task UnknownMethod_ReturnsMethodNotFound(string method)
    {
        await using var session = Open();

        var response = await SendAsync(session.Token, $$"""{"jsonrpc":"2.0","id":1,"method":"{{method}}"}""");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        await AssertErrorAsync(-32601, response);
    }

    [TestMethod]
    [DataRow("{broken", -32700)]
    [DataRow("", -32700)]
    [DataRow("[]", -32600)]
    [DataRow("null", -32600)]
    [DataRow("{}", -32600)]
    [DataRow("""{"jsonrpc":"1.0","id":1,"method":"ping"}""", -32600)]
    [DataRow("""{"jsonrpc":"2.0","id":1,"method":7}""", -32600)]
    [DataRow("""{"jsonrpc":"2.0","id":null,"method":"ping"}""", -32600)]
    public async Task MalformedMessage_Returns400(string message, int code)
    {
        await using var session = Open();

        var response = await SendAsync(session.Token, message);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        await AssertErrorAsync(code, response);
    }

    [TestMethod]
    [DataRow("2025-06-18", HttpStatusCode.OK)]
    [DataRow("2025-11-25", HttpStatusCode.OK)]
    [DataRow("2026-07-28", HttpStatusCode.BadRequest)]
    public async Task ProtocolVersionHeader_IsOnlyAcceptedWhenSupported(string version, HttpStatusCode expected)
    {
        await using var session = Open();

        var response = await SendAsync(
            session.Token,
            Ping,
            request => request.Headers.Add("MCP-Protocol-Version", version));

        Assert.AreEqual(expected, response.StatusCode);
    }

    [TestMethod]
    public async Task ListTools_DescribesEachLookup()
    {
        await using var session = Open(CreateTool("get_progress"), CreateTool("get_mock_exams") with { Parameters = [] });

        var result = await GetResultAsync(session, """{"jsonrpc":"2.0","id":1,"method":"tools/list"}""");

        Assert.AreEqual(
            """
            [{"name":"get_progress","description":"About get_progress","inputSchema":{"type":"object","properties":{"topic":{"type":"string","description":"Subject"}},"additionalProperties":false},"annotations":{"readOnlyHint":true}},{"name":"get_mock_exams","description":"About get_mock_exams","inputSchema":{"type":"object","properties":{},"additionalProperties":false},"annotations":{"readOnlyHint":true}}]
            """,
            result.GetProperty("tools").GetRawText());
    }

    [TestMethod]
    public async Task CallTool_RunsTheLookupWithTheArguments()
    {
        await using var session = Open(CreateTool("get_progress", (input, _) =>
            Task.FromResult($"Você acertou 70% em {input.GetString("topic")}.")));

        AssertAnswer("Você acertou 70% em crase.", isError: false, await GetResultAsync(session, CallProgress));
    }

    [TestMethod]
    [DataRow("""{"name":"get_progress"}""")]
    [DataRow("""{"name":"get_progress","arguments":null}""")]
    [DataRow("""{"name":"get_progress","arguments":{}}""")]
    public async Task CallTool_WithoutArguments_RunsTheLookup(string parameters)
    {
        await using var session = Open(CreateTool("get_progress", (input, _) =>
            Task.FromResult(input.GetString("topic") ?? "tudo")));

        AssertAnswer("tudo", isError: false, await GetResultAsync(session, CreateCall(parameters)));
    }

    [TestMethod]
    [DataRow("{}")]
    [DataRow("[]")]
    [DataRow("""{"name":7}""")]
    [DataRow("""{"name":"get_progress","arguments":"crase"}""")]
    public async Task CallTool_InvalidParameters_ReturnsInvalidParams(string parameters)
    {
        await using var session = Open();

        await AssertErrorAsync(-32602, await SendAsync(session.Token, CreateCall(parameters)));
    }

    [TestMethod]
    public async Task CallTool_UnknownLookup_TellsTheModel()
    {
        await using var session = Open();

        var result = await GetResultAsync(session, CreateCall("""{"name":"delete_everything"}"""));

        AssertAnswer("Essa consulta não existe.", isError: true, result);
    }

    [TestMethod]
    public async Task CallTool_SeventhLookup_TellsTheModelToAnswer()
    {
        var runs = 0;
        await using var session = Open(CreateTool("get_progress", (_, _) => Task.FromResult($"{++runs}")));
        for (var call = 1; call <= 6; call++)
        {
            AssertAnswer($"{call}", isError: false, await GetResultAsync(session, CallProgress));
        }

        var result = await GetResultAsync(session, CallProgress);

        AssertAnswer("Você já fez todas as consultas permitidas. Responda com o que já tem.", isError: true, result);
        Assert.AreEqual(6, runs);
    }

    [TestMethod]
    public async Task CallTool_AtTheSameTime_RunsOneLookupAtATime()
    {
        var running = 0;
        var overlapped = false;
        await using var session = Open(CreateTool("get_progress", async (_, cancellationToken) =>
        {
            overlapped |= Interlocked.Increment(ref running) > 1;
            await Task.Delay(30, cancellationToken);
            Interlocked.Decrement(ref running);
            return "ok";
        }));

        var results = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => GetResultAsync(session, CallProgress)));

        Assert.IsFalse(overlapped);
        Assert.IsTrue(results.All(result => !result.GetProperty("isError").GetBoolean()));
    }

    [TestMethod]
    public async Task CallTool_LookupFails_HidesTheReasonFromTheModelAndTheLog()
    {
        var logs = new RecordingLoggerProvider();
        await using var api = _api.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Trace).AddProvider(logs))));
        await using var session = api.Services.GetRequiredService<TutorToolSessions>().Open(
            [CreateTool("get_progress", (_, _) => throw new InvalidOperationException("segredo do banco"))]);

        var result = await GetResultAsync(session, CallProgress, api.CreateClient());

        AssertAnswer("A consulta falhou. Responda com o que já tem.", isError: true, result);
        var written = string.Join('\n', logs.Lines);
        Assert.Contains(nameof(InvalidOperationException), written);
        foreach (var secret in new[] { "segredo do banco", "crase", session.Token })
        {
            Assert.DoesNotContain(secret, written);
        }
    }

    [TestMethod]
    public async Task Dispose_WaitsForTheRunningLookupAndRefusesTheNext()
    {
        var started = new TaskCompletionSource();
        var finish = new TaskCompletionSource();
        var runs = 0;
        var session = Open(CreateTool("get_progress", async (_, _) =>
        {
            runs++;
            started.TrySetResult();
            await finish.Task;
            return "ok";
        }));
        var running = GetResultAsync(session, CallProgress);
        await started.Task.WaitAsync(Token);
        var waiting = SendAsync(session.Token, CallProgress);

        var closing = session.DisposeAsync().AsTask();
        await Task.Delay(50, Token);
        Assert.IsFalse(closing.IsCompleted);
        finish.SetResult();
        await closing.WaitAsync(Token);
        await session.DisposeAsync();

        AssertAnswer("ok", isError: false, await running);
        await waiting;
        await AssertProblemAsync(HttpStatusCode.Unauthorized, await SendAsync(session.Token, CallProgress));
        Assert.AreEqual(1, runs);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("Bearer")]
    [DataRow("Bearer wrong")]
    [DataRow("Basic wrong")]
    public async Task WrongToken_Returns401(string? authorization)
    {
        await using var session = Open();

        var response = await SendAsync(token: null, Ping, request =>
        {
            if (authorization is not null)
            {
                request.Headers.TryAddWithoutValidation("Authorization", authorization);
            }
        });

        await AssertProblemAsync(HttpStatusCode.Unauthorized, response);
    }

    [TestMethod]
    public async Task LoginCookie_IsNotEnough()
    {
        var client = await _api.CreateSignedInClientAsync("ana@example.com", Token);

        await AssertProblemAsync(HttpStatusCode.Unauthorized, await SendAsync(token: null, Ping, client: client));
    }

    [TestMethod]
    [DataRow("https://web.test")]
    [DataRow("https://evil.example")]
    [DataRow("null")]
    public async Task AnyOrigin_Returns403(string origin)
    {
        await using var session = Open();

        var response = await SendAsync(
            session.Token,
            Ping,
            request => request.Headers.Add("Origin", origin));

        await AssertProblemAsync(HttpStatusCode.Forbidden, response);
    }

    [TestMethod]
    [DataRow("GET")]
    [DataRow("DELETE")]
    public async Task OtherMethods_Return405(string method)
    {
        await using var session = Open();

        var response = await SendAsync(session.Token, message: null, request => request.Method = new HttpMethod(method));

        await AssertProblemAsync(HttpStatusCode.MethodNotAllowed, response);
        Assert.Contains("POST", response.Content.Headers.Allow);
    }

    [TestMethod]
    public async Task Sessions_OnlySeeTheirOwnLookups()
    {
        await using var ana = Open(CreateTool("get_progress", (_, _) => Task.FromResult("ana")));
        await using var bia = Open(CreateTool("get_progress", (_, _) => Task.FromResult("bia")));

        AssertAnswer("ana", isError: false, await GetResultAsync(ana, CallProgress));
        AssertAnswer("bia", isError: false, await GetResultAsync(bia, CallProgress));
        Assert.AreNotEqual(ana.Token, bia.Token);
    }

    [TestMethod]
    public async Task FeatureOff_RouteDoesNotExist()
    {
        await using var api = await ApiFactory.CreateAsync(Token);
        var client = await api.CreateSignedInClientAsync("ana@example.com", Token);

        await AssertProblemAsync(HttpStatusCode.NotFound, await SendAsync(token: null, Ping, client: client));
    }

    [TestMethod]
    public async Task OpenApi_DoesNotMentionTheRoute()
    {
        Assert.DoesNotContain("/mcp", await _client.GetStringAsync("/openapi/v1.json", Token));
    }

    private static TutorTool CreateTool(
        string name,
        Func<TutorToolInput, CancellationToken, Task<string>>? run = null) => new(
        name,
        $"About {name}",
        TutorSource.Progress,
        [new("topic", "string", "Subject")],
        run ?? ((_, _) => Task.FromResult("ok")));

    private static string CreateCall(string parameters) =>
        $$"""{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{{parameters}}}""";

    private static void AssertAnswer(string text, bool isError, JsonElement result)
    {
        var content = Assert.ContainsSingle(result.GetProperty("content").EnumerateArray());
        Assert.AreEqual("text", content.GetProperty("type").GetString());
        Assert.AreEqual(text, content.GetProperty("text").GetString());
        Assert.AreEqual(isError, result.GetProperty("isError").GetBoolean());
    }

    private async Task AssertErrorAsync(int code, HttpResponseMessage response)
    {
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Token));
        Assert.AreEqual("2.0", body.RootElement.GetProperty("jsonrpc").GetString());
        Assert.AreEqual(code, body.RootElement.GetProperty("error").GetProperty("code").GetInt32());
        Assert.IsFalse(body.RootElement.TryGetProperty("result", out _));
    }

    private async Task AssertProblemAsync(HttpStatusCode expected, HttpResponseMessage response)
    {
        Assert.AreEqual(expected, response.StatusCode, await response.Content.ReadAsStringAsync(Token));
        Assert.AreEqual("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    private TutorToolSession Open(params TutorTool[] tools) =>
        _api.Services.GetRequiredService<TutorToolSessions>().Open(tools);

    private async Task<JsonElement> GetResultAsync(
        TutorToolSession session,
        string message,
        HttpClient? client = null)
    {
        var response = await SendAsync(session.Token, message, client: client);
        var body = await response.Content.ReadAsStringAsync(Token);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, body);
        return JsonSerializer.Deserialize<JsonElement>(body).GetProperty("result");
    }

    private async Task<HttpResponseMessage> SendAsync(
        string? token,
        string? message,
        Action<HttpRequestMessage>? configure = null,
        HttpClient? client = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Url);
        if (message is not null)
        {
            request.Content = new StringContent(message, Encoding.UTF8, "application/json");
        }

        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        configure?.Invoke(request);
        return await (client ?? _client).SendAsync(request, Token);
    }
}
