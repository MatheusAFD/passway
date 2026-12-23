using System.Text.Json;
using System.Threading.Channels;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Passway.Api.AiAccounts;
using Passway.Api.Tutor;
using Passway.Data.Entities;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class ChatGptTutorModelTests(TestContext testContext)
{
    private const string TokenVariable = "PASSWAY_TOOLS_TOKEN";

    private const string Completed =
        """{"method":"turn/completed","params":{"threadId":"thread-1","turn":{"id":"turn-1","status":"completed","error":null}}}""";

    private static readonly TutorPrompt Prompt = new(
        "Instruções",
        "<questao>Enunciado</questao>",
        [new("Primeira pergunta", "Primeira resposta")],
        "Segunda pergunta");

    private static readonly TutorPrompt PromptWithTools = Prompt with
    {
        Tools = [CreateTool("get_progress", TutorSource.Progress), CreateTool("get_mock_exams", TutorSource.MockExams)],
    };

    private CancellationToken Token => testContext.CancellationToken;

    [TestMethod]
    public async Task Reply_ChecksTheAccountBeforeAskingAnything()
    {
        var codex = new ScriptedCodex { Events = [Completed] };

        await ReplyAsync(codex);

        CollectionAssert.AreEqual(
            new[] { "initialize", "initialized", "account/read", "config/read", "thread/start", "turn/start" },
            codex.SentMethods);
    }

    [TestMethod]
    public async Task Reply_SendsTheInstructionsAndTheConversation()
    {
        var codex = new ScriptedCodex { Events = [Completed] };

        await ReplyAsync(codex);

        var thread = codex.ReadParams("thread/start");
        Assert.AreEqual("Instruções", thread.GetProperty("baseInstructions").GetString());
        Assert.IsFalse(thread.TryGetProperty("model", out _));
        var turn = codex.ReadParams("turn/start");
        Assert.AreEqual("thread-1", turn.GetProperty("threadId").GetString());
        Assert.AreEqual("low", turn.GetProperty("effort").GetString());
        var input = Assert.ContainsSingle(turn.GetProperty("input").EnumerateArray());
        Assert.AreEqual("text", input.GetProperty("type").GetString());
        var text = input.GetProperty("text").GetString()!;
        foreach (var part in new[] { "Enunciado", "Primeira pergunta", "Primeira resposta", "Segunda pergunta" })
        {
            Assert.Contains(part, text);
        }
    }

    [TestMethod]
    public async Task Reply_GivesTheTextInPiecesAndThenTheUsage()
    {
        var codex = new ScriptedCodex
        {
            Events =
            [
                ItemStarted("""{"type":"userMessage","id":"item-0","content":[]}"""),
                ItemStarted("""{"type":"reasoning","id":"item-1"}"""),
                ItemStarted("""{"type":"agentMessage","id":"item-2","text":""}"""),
                Delta("item-2", "O item "),
                Delta("item-2", "troca a regra."),
                Usage(input: 2900, cached: 2000, output: 120),
                Completed,
            ],
        };

        var events = await ReplyAsync(codex);

        TutorModelEvent[] expected =
        [
            new TutorModelText("O item "),
            new TutorModelText("troca a regra."),
            new TutorModelUsage("gpt-default", InputTokens: 900, CachedInputTokens: 2000, OutputTokens: 120),
        ];
        CollectionAssert.AreEqual(expected, events);
    }

    [TestMethod]
    public async Task Reply_AnotherModelAnswers_ReportsThatOne()
    {
        var codex = new ScriptedCodex
        {
            Events =
            [
                """{"method":"model/rerouted","params":{"threadId":"thread-1","turnId":"turn-1","fromModel":"gpt-default","toModel":"gpt-other","reason":"highRiskCyberActivity"}}""",
                Usage(input: 10, cached: 0, output: 5),
                Completed,
            ],
        };

        var events = await ReplyAsync(codex);

        Assert.AreEqual("gpt-other", events.OfType<TutorModelUsage>().Single().Model);
    }

    [TestMethod]
    public async Task Reply_TwoMessages_AreSeparated()
    {
        var codex = new ScriptedCodex
        {
            Events = [Delta("item-1", "Vou "), Delta("item-1", "ver."), Delta("item-2", "O item "), Delta("item-2", "é errado."), Completed],
        };

        var events = await ReplyAsync(codex);

        Assert.AreEqual(
            "Vou ver.\n\nO item é errado.",
            string.Concat(events.OfType<TutorModelText>().Select(text => text.Text)));
    }

    [TestMethod]
    public async Task Reply_EventsBeforeTheTurnIsConfirmed_AreNotLost()
    {
        var codex = new ScriptedCodex { EventsBeforeTheTurn = [Delta("item-1", "Cedo")], Events = [Completed] };

        var events = await ReplyAsync(codex);

        Assert.AreEqual(new TutorModelText("Cedo"), Assert.ContainsSingle(events));
    }

    [TestMethod]
    public async Task Reply_LookupStarts_GivesItsSource()
    {
        var codex = new ScriptedCodex
        {
            Events = [ToolCall("passway", "get_mock_exams"), ToolCall("passway", "list_mcp_resources"), Completed],
        };

        var events = await ReplyAsync(codex, PromptWithTools);

        Assert.AreEqual(new TutorModelSource(TutorSource.MockExams), Assert.ContainsSingle(events));
    }

    [TestMethod]
    public async Task Reply_ToolWithoutASource_GivesNoSource()
    {
        var codex = new ScriptedCodex { Events = [ToolCall("passway", "propose_day_off"), Completed] };

        var events = await ReplyAsync(codex, Prompt with { Tools = [CreateTool("propose_day_off", source: null)] });

        Assert.IsEmpty(events);
    }

    [TestMethod]
    public async Task Reply_RunsWithoutAccessToTheComputer()
    {
        var codex = new ScriptedCodex { Events = [Completed] };

        await ReplyAsync(codex);

        Assert.AreEqual("codex", codex.Command!.Program);
        Assert.AreEqual("app-server", codex.Command.Arguments[^1]);
        foreach (var feature in new[] { "shell_tool", "view_image", "image_generation", "apps", "plugins", "hooks", "memories", "multi_agent_v2" })
        {
            var index = codex.Command.Arguments.ToList().IndexOf(feature);
            Assert.IsGreaterThan(0, index, feature);
            Assert.AreEqual("--disable", codex.Command.Arguments[index - 1]);
        }

        var thread = codex.ReadParams("thread/start");
        Assert.AreEqual("openai", thread.GetProperty("modelProvider").GetString());
        Assert.AreEqual("read-only", thread.GetProperty("sandbox").GetString());
        Assert.AreEqual("never", thread.GetProperty("approvalPolicy").GetString());
        Assert.AreEqual(0, thread.GetProperty("environments").GetArrayLength());
        Assert.IsTrue(thread.GetProperty("ephemeral").GetBoolean());
        Assert.IsTrue(codex.ReadParams("initialize").GetProperty("capabilities").GetProperty("experimentalApi").GetBoolean());
        var config = thread.GetProperty("config");
        Assert.AreEqual("disabled", config.GetProperty("web_search").GetString());
        Assert.AreEqual(0, config.GetProperty("project_doc_max_bytes").GetInt32());
        Assert.AreEqual(0, config.GetProperty("notify").GetArrayLength());
        Assert.IsFalse(config.GetProperty("agents").GetProperty("enabled").GetBoolean());
        Assert.IsFalse(config.GetProperty("skills").GetProperty("include_instructions").GetBoolean());
    }

    [TestMethod]
    public async Task Reply_NeverForcesAKindOfLogin()
    {
        var codex = new ScriptedCodex { Events = [Completed] };

        await ReplyAsync(codex, PromptWithTools);

        Assert.DoesNotContain("forced_login_method", string.Join(' ', codex.Command!.Arguments));
        Assert.DoesNotContain("forced_login_method", string.Concat(codex.Sent));
    }

    [TestMethod]
    public async Task Reply_PersonHasTheirOwnServers_TurnsThemOff()
    {
        var codex = new ScriptedCodex
        {
            Results = { ["config/read"] = """{"config":{"mcp_servers":{"my.files":{"command":"files","env":{"KEY":"secret"}}}},"origins":{}}""" },
            Events = [Completed],
        };

        await ReplyAsync(codex);

        var server = Assert.ContainsSingle(ReadServers(codex).EnumerateObject());
        Assert.AreEqual("my.files", server.Name);
        Assert.AreEqual("""{"enabled":false}""", server.Value.GetRawText());
    }

    [TestMethod]
    public async Task Reply_WithTools_OpensOnlyTheStudyServer()
    {
        var codex = new ScriptedCodex { Events = [Completed] };

        await ReplyAsync(codex, PromptWithTools);

        var server = Assert.ContainsSingle(ReadServers(codex).EnumerateObject());
        Assert.AreEqual("passway", server.Name);
        Assert.AreEqual("http://localhost:4000/mcp/tutor", server.Value.GetProperty("url").GetString());
        Assert.AreEqual(TokenVariable, server.Value.GetProperty("bearer_token_env_var").GetString());
        Assert.AreEqual("approve", server.Value.GetProperty("default_tools_approval_mode").GetString());
        Assert.IsTrue(server.Value.GetProperty("required").GetBoolean());
        CollectionAssert.AreEqual(
            new[] { "get_progress", "get_mock_exams" },
            server.Value.GetProperty("enabled_tools").EnumerateArray().Select(name => name.GetString()).ToArray());
    }

    [TestMethod]
    public async Task Reply_WithTools_SendsTheTokenOnlyInTheEnvironment()
    {
        var codex = new ScriptedCodex { Events = [Completed] };

        await ReplyAsync(codex, PromptWithTools);

        var token = codex.Command!.Environment[TokenVariable];
        Assert.IsGreaterThan(20, token.Length);
        Assert.DoesNotContain(token, string.Join(' ', codex.Command.Arguments));
        Assert.DoesNotContain(token, string.Concat(codex.Sent));
    }

    [TestMethod]
    public async Task Reply_WithoutTools_OpensNoServer()
    {
        var codex = new ScriptedCodex { Events = [Completed] };

        await ReplyAsync(codex);

        Assert.IsEmpty(ReadServers(codex).EnumerateObject());
        Assert.IsFalse(codex.Command!.Environment.ContainsKey(TokenVariable));
    }

    [TestMethod]
    [DataRow("""{"account":null,"requiresOpenaiAuth":true}""")]
    [DataRow("""{"account":{"type":"apiKey"},"requiresOpenaiAuth":true}""")]
    public async Task Reply_NotASubscription_AsksNothing(string account)
    {
        var codex = new ScriptedCodex { Results = { ["account/read"] = account } };

        await AssertFailsAsync(TutorFailure.AccountNotConnected, codex);

        CollectionAssert.DoesNotContain(codex.SentMethods, "thread/start");
        Assert.IsTrue(codex.IsDisposed);
    }

    [TestMethod]
    public async Task Reply_ProgramIsMissing_IsNotConnected() =>
        await AssertFailsAsync(TutorFailure.AccountNotConnected, new ScriptedCodex { IsInstalled = false });

    [TestMethod]
    [DataRow("failed", "\"usageLimitExceeded\"", TutorFailure.UsageLimit)]
    [DataRow("failed", "\"unauthorized\"", TutorFailure.AccountNotConnected)]
    [DataRow("failed", "\"serverOverloaded\"", TutorFailure.Interrupted)]
    [DataRow("failed", """{"httpConnectionFailed":{"httpStatusCode":503}}""", TutorFailure.Interrupted)]
    [DataRow("failed", "null", TutorFailure.Interrupted)]
    [DataRow("interrupted", null, TutorFailure.Interrupted)]
    public async Task Reply_TurnFails_SaysWhyAfterTheUsage(string status, string? errorInfo, TutorFailure expected)
    {
        var error = errorInfo is null ? "null" : $$"""{"message":"Falhou","codexErrorInfo":{{errorInfo}} }""";
        var codex = new ScriptedCodex
        {
            Events =
            [
                Usage(input: 10, cached: 0, output: 5),
                $$"""{"method":"turn/completed","params":{"threadId":"thread-1","turn":{"id":"turn-1","status":"{{status}}","error":{{error}} } } }""",
            ],
        };
        var events = new List<TutorModelEvent>();

        await AssertFailsAsync(expected, codex, events: events);

        Assert.IsInstanceOfType<TutorModelUsage>(Assert.ContainsSingle(events));
        Assert.IsTrue(codex.IsDisposed);
    }

    [TestMethod]
    public async Task Reply_TemporaryError_KeepsGoing()
    {
        var codex = new ScriptedCodex
        {
            Events =
            [
                """{"method":"error","params":{"error":{"message":"Falhou","codexErrorInfo":"serverOverloaded"},"willRetry":true,"threadId":"thread-1","turnId":"turn-1"}}""",
                Delta("item-1", "Pronto"),
                Completed,
            ],
        };

        var events = await ReplyAsync(codex);

        Assert.AreEqual(new TutorModelText("Pronto"), Assert.ContainsSingle(events));
    }

    [TestMethod]
    [DataRow("account/read")]
    [DataRow("config/read")]
    [DataRow("thread/start")]
    [DataRow("turn/start")]
    public async Task Reply_ProgramRefusesOrStops_IsInterrupted(string method)
    {
        await AssertFailsAsync(TutorFailure.Interrupted, new ScriptedCodex { RefusedMethod = method });
        await AssertFailsAsync(TutorFailure.Interrupted, new ScriptedCodex { StopsAtMethod = method });
    }

    [TestMethod]
    public async Task Reply_ProgramEndsInTheMiddle_IsInterrupted()
    {
        var codex = new ScriptedCodex { Events = [Delta("item-1", "O item ")], EndsAfterEvents = true };

        await AssertFailsAsync(TutorFailure.Interrupted, codex);

        Assert.IsTrue(codex.IsDisposed);
    }

    [TestMethod]
    [DataRow("""{"type":"commandExecution","id":"item-1","command":"ls"}""")]
    [DataRow("""{"type":"fileChange","id":"item-1","changes":[]}""")]
    [DataRow("""{"type":"webSearch","id":"item-1","query":"crase"}""")]
    [DataRow("""{"type":"imageGeneration","id":"item-1"}""")]
    [DataRow("""{"type":"dynamicToolCall","id":"item-1","tool":"get_progress"}""")]
    [DataRow("""{"type":"mcpToolCall","id":"item-1","server":"my-files","tool":"get_progress"}""")]
    public async Task Reply_ModelTriesAnythingElse_StopsTheTurn(string item)
    {
        var codex = new ScriptedCodex { Events = [ItemStarted(item), Delta("item-2", "Li o arquivo"), Completed] };
        var events = new List<TutorModelEvent>();

        await AssertFailsAsync(TutorFailure.Interrupted, codex, PromptWithTools, events);

        Assert.IsEmpty(events);
        Assert.IsTrue(codex.IsDisposed);
    }

    [TestMethod]
    [DataRow("item/commandExecution/requestApproval", "7")]
    [DataRow("item/fileChange/requestApproval", "\"request-7\"")]
    [DataRow("item/permissions/requestApproval", "7")]
    [DataRow("mcpServer/elicitation/request", "7")]
    [DataRow("item/tool/requestUserInput", "7")]
    public async Task Reply_ProgramAsksForPermission_IsRefused(string method, string id)
    {
        var codex = new ScriptedCodex
        {
            Events = [$$"""{"id":{{id}},"method":"{{method}}","params":{"threadId":"thread-1"} }""", Completed],
        };

        await ReplyAsync(codex);

        using var answer = JsonDocument.Parse(codex.Sent[^1]);
        Assert.AreEqual(id, answer.RootElement.GetProperty("id").GetRawText());
        Assert.IsTrue(answer.RootElement.TryGetProperty("error", out _));
        Assert.IsFalse(answer.RootElement.TryGetProperty("result", out _));
    }

    [TestMethod]
    public async Task Reply_PersonLeaves_StopsTheProgram()
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(Token);
        var codex = new ScriptedCodex { SilentMethod = "turn/start", OnSilence = cancellation.Cancel };

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => ReplyAsync(codex, PromptWithTools, cancellationToken: cancellation.Token));

        Assert.IsTrue(codex.IsDisposed);
    }

    private static TutorTool CreateTool(string name, TutorSource? source) =>
        new(name, "Acertos", source, [], (_, _) => Task.FromResult(string.Empty));

    [TestMethod]
    public async Task Reply_WebSearch_TurnsOnOnlyTheSearchAndGivesThePages()
    {
        var codex = new ScriptedCodex
        {
            Events =
            [
                ItemStarted("""{"type":"webSearch","id":"item-1","query":"","action":null,"results":null}"""),
                ItemCompleted("""{"type":"webSearch","id":"item-1","query":"concursos","results":[{"type":"text_result","url":"https://a.example.com/1"},{"type":"other"}]}"""),
                ItemCompleted("""{"type":"webSearch","id":"item-2","query":"concursos","results":null}"""),
                Delta("item-3", "{}"),
                Completed,
            ],
        };

        var events = await ReplyAsync(codex, Prompt with { CanSearchWeb = true });

        Assert.AreEqual(
            "live",
            codex.ReadParams("thread/start").GetProperty("config").GetProperty("web_search").GetString());
        CollectionAssert.AreEqual(
            new[] { "https://a.example.com/1" },
            Assert.ContainsSingle(events.OfType<TutorModelPages>()).Urls.ToArray());
    }

    [TestMethod]
    [DataRow("""{"type":"commandExecution","id":"item-1","command":"ls"}""")]
    [DataRow("""{"type":"mcpToolCall","id":"item-1","server":"my-files","tool":"read"}""")]
    public async Task Reply_WebSearch_StillStopsAtAnythingElse(string item)
    {
        var codex = new ScriptedCodex { Events = [ItemStarted(item), Completed] };

        await AssertFailsAsync(TutorFailure.Interrupted, codex, Prompt with { CanSearchWeb = true });
    }

    [TestMethod]
    public async Task Reply_WithTools_WaitsForALookupThatSearchesTheWeb()
    {
        var codex = new ScriptedCodex { Events = [Completed] };

        await ReplyAsync(codex, PromptWithTools);

        Assert.AreEqual(200, ReadServers(codex).GetProperty("passway").GetProperty("tool_timeout_sec").GetInt32());
    }

    private static string ItemCompleted(string item) =>
        $$"""{"method":"item/completed","params":{"item":{{item}},"threadId":"thread-1","turnId":"turn-1","completedAtMs":1} }""";

    private static string ItemStarted(string item) =>
        $$"""{"method":"item/started","params":{"item":{{item}},"threadId":"thread-1","turnId":"turn-1","startedAtMs":1} }""";

    private static string ToolCall(string server, string tool) => ItemStarted(
        $$"""{"type":"mcpToolCall","id":"call-1","server":"{{server}}","tool":"{{tool}}","status":"inProgress","arguments":{} }""");

    private static string Delta(string itemId, string text) =>
        $$"""{"method":"item/agentMessage/delta","params":{"threadId":"thread-1","turnId":"turn-1","itemId":"{{itemId}}","delta":"{{text}}"} }""";

    private static string Usage(int input, int cached, int output) =>
        $$"""{"method":"thread/tokenUsage/updated","params":{"threadId":"thread-1","turnId":"turn-1","tokenUsage":{"total":{"totalTokens":1,"inputTokens":{{input}},"cachedInputTokens":{{cached}},"outputTokens":{{output}},"reasoningOutputTokens":0},"last":{"totalTokens":1,"inputTokens":1,"cachedInputTokens":0,"outputTokens":1,"reasoningOutputTokens":0},"modelContextWindow":null} } }""";

    private static JsonElement ReadServers(ScriptedCodex codex) =>
        codex.ReadParams("thread/start").GetProperty("config").GetProperty("mcp_servers");

    private async Task AssertFailsAsync(
        TutorFailure expected,
        ScriptedCodex codex,
        TutorPrompt? prompt = null,
        List<TutorModelEvent>? events = null)
    {
        var exception = await Assert.ThrowsExactlyAsync<TutorModelException>(() => ReplyAsync(codex, prompt, events));

        Assert.AreEqual(expected, exception.Failure);
    }

    private async Task<List<TutorModelEvent>> ReplyAsync(
        ScriptedCodex codex,
        TutorPrompt? prompt = null,
        List<TutorModelEvent>? events = null,
        CancellationToken? cancellationToken = null)
    {
        await using var api = codex.CreateApi();
        var tutor = api.Services.GetRequiredKeyedService<ITutorModel>(AiProvider.ChatGpt);
        events ??= [];
        await foreach (var item in tutor.ReplyAsync(prompt ?? Prompt, cancellationToken ?? Token))
        {
            events.Add(item);
        }

        return events;
    }
}

internal sealed class ScriptedCodex : ICommandRunner, IRunningCommand
{
    private readonly Channel<string> _output = Channel.CreateUnbounded<string>();

    public Dictionary<string, string> Results { get; } = new()
    {
        ["initialize"] = """{"userAgent":"codex","codexHome":"/home/ana/.codex","platformFamily":"unix","platformOs":"macos"}""",
        ["account/read"] = """{"account":{"type":"chatgpt","email":"ana@example.com","planType":"plus"},"requiresOpenaiAuth":true}""",
        ["config/read"] = """{"config":{"model":null},"origins":{}}""",
        ["thread/start"] = """{"thread":{"id":"thread-1"},"model":"gpt-default","modelProvider":"openai"}""",
        ["turn/start"] = """{"turn":{"id":"turn-1","status":"inProgress"}}""",
    };

    public IReadOnlyList<string> EventsBeforeTheTurn { get; init; } = [];

    public IReadOnlyList<string> Events { get; init; } = [];

    public bool EndsAfterEvents { get; init; }

    public bool IsInstalled { get; init; } = true;

    public string? RefusedMethod { get; init; }

    public string? StopsAtMethod { get; init; }

    public string? SilentMethod { get; init; }

    public Action? OnSilence { get; init; }

    public Command? Command { get; private set; }

    public List<string> Sent { get; } = [];

    public string[] SentMethods => [.. Sent.Select(ReadMethod).OfType<string>()];

    public bool IsDisposed { get; private set; }

    public WebApplicationFactory<Program> CreateApi() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:Default", "Host=localhost;Database=never-opened");
            builder.UseSetting("AllowedOrigins:0", ApiFactory.WebOrigin);
            builder.UseSetting("Auth:WebBaseUrl", ApiFactory.WebOrigin);
            builder.UseSetting("Email:From", "Passway <passway@example.com>");
            builder.UseSetting("Email:ResendApiKey", "test-key");
            builder.UseSetting("Tutor:Provider", "Subscription");
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IValidateOptions<TutorOptions>>();
                services.AddSingleton<ICommandRunner>(this);
            });
        });

    public JsonElement ReadParams(string method)
    {
        var line = Sent.Single(line => ReadMethod(line) == method);
        return JsonSerializer.Deserialize<JsonElement>(line).GetProperty("params");
    }

    public IRunningCommand Start(Command command)
    {
        Command = command;
        return IsInstalled ? this : throw new CommandNotInstalledException(command.Program);
    }

    public Task WriteLineAsync(string line, CancellationToken cancellationToken)
    {
        Sent.Add(line);
        using var message = JsonDocument.Parse(line);
        if (ReadMethod(line) is { } method && message.RootElement.TryGetProperty("id", out var id))
        {
            Answer(method, id.GetRawText());
        }

        return Task.CompletedTask;
    }

    public void CloseInput() => _output.Writer.TryComplete();

    public IAsyncEnumerable<string> ReadLinesAsync(CancellationToken cancellationToken) =>
        _output.Reader.ReadAllAsync(cancellationToken);

    public Task<int> WaitForExitAsync(CancellationToken cancellationToken) => Task.FromResult(0);

    public ValueTask DisposeAsync()
    {
        IsDisposed = true;
        _output.Writer.TryComplete();
        return ValueTask.CompletedTask;
    }

    private static string? ReadMethod(string line)
    {
        using var message = JsonDocument.Parse(line);
        return message.RootElement.TryGetProperty("method", out var method) ? method.GetString() : null;
    }

    private void Answer(string method, string id)
    {
        if (method == SilentMethod)
        {
            OnSilence?.Invoke();
            return;
        }

        if (method == StopsAtMethod)
        {
            _output.Writer.Complete();
            return;
        }

        if (method == RefusedMethod)
        {
            Write([$$"""{"id":{{id}},"error":{"code":-32600,"message":"Recusado"} }"""]);
            return;
        }

        var isTurn = method == "turn/start";
        Write(isTurn ? EventsBeforeTheTurn : []);
        Write([$$"""{"id":{{id}},"result":{{Results[method]}} }"""]);
        Write(isTurn ? Events : []);
        if (isTurn && EndsAfterEvents)
        {
            _output.Writer.Complete();
        }
    }

    private void Write(IEnumerable<string> lines)
    {
        foreach (var line in lines)
        {
            _output.Writer.TryWrite(line);
        }
    }
}
