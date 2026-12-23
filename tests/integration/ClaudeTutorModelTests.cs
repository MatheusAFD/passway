using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Passway.Api.AiAccounts;
using Passway.Api.Tutor;
using Passway.Data.Entities;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class ClaudeTutorModelTests(TestContext testContext)
{
    private const string Init =
        """{"type":"system","subtype":"init","tools":[],"mcp_servers":[],"apiKeySource":"none"}""";

    private const string InitWithTools =
        """{"type":"system","subtype":"init","tools":[],"mcp_servers":[{"name":"passway","status":"connected"}],"apiKeySource":"none"}""";

    private const string MessageStart =
        """{"type":"stream_event","event":{"type":"message_start","message":{"model":"claude-sonnet-5-6-served","content":[]}}}""";

    private static readonly string Success = Result();

    private static readonly TutorPrompt Prompt = new(
        "Instruções",
        "<questao>Enunciado</questao>",
        [new("Primeira pergunta", "Primeira resposta")],
        "Segunda pergunta");

    private static readonly TutorPrompt PromptWithTools = Prompt with
    {
        Tools = [CreateTool("get_progress", TutorSource.Progress), CreateTool("get_mock_exams", TutorSource.MockExams)],
    };

    [TestMethod]
    public async Task Reply_WithoutTools_StartsTheProgramWithEverythingTurnedOff()
    {
        var commands = new FakeCommandRunner(Init, Text("Oi"), Success);

        await ReplyAsync(commands);

        var command = Assert.ContainsSingle(commands.Started).Command;
        Assert.AreEqual("claude", command.Program);
        CollectionAssert.AreEqual(
            new[]
            {
                "-p",
                "--model", "claude-sonnet-5-6",
                "--system-prompt", "Instruções",
                "--tools", "",
                "--setting-sources", "",
                "--strict-mcp-config",
                "--disable-slash-commands",
                "--no-session-persistence",
                "--max-turns", "5",
                "--effort", "low",
                "--permission-mode", "dontAsk",
                "--output-format", "stream-json",
                "--include-partial-messages",
                "--verbose",
            },
            command.Arguments.ToArray());
        Assert.IsFalse(command.Environment.ContainsKey("PASSWAY_TOOLS_TOKEN"));
    }

    [TestMethod]
    public async Task Reply_WithTools_AddsTheServerAndAllowsOnlyItsLookups()
    {
        var commands = new FakeCommandRunner(InitWithTools, Text("Oi"), Success);

        await ReplyAsync(commands, PromptWithTools);

        var command = Assert.ContainsSingle(commands.Started).Command;
        CollectionAssert.AreEqual(
            new[]
            {
                "--mcp-config",
                """{"mcpServers":{"passway":{"type":"http","url":"http://localhost:4000/mcp/tutor","headers":{"Authorization":"Bearer ${PASSWAY_TOOLS_TOKEN}"}}}}""",
                "--allowedTools",
                "mcp__passway__get_progress,mcp__passway__get_mock_exams",
            },
            command.Arguments.TakeLast(4).ToArray());
    }

    [TestMethod]
    public async Task Reply_WithTools_PassesTheTokenOnlyInTheEnvironment()
    {
        var commands = new FakeCommandRunner(InitWithTools, Text("Oi"), Success);

        await ReplyAsync(commands, PromptWithTools);

        var command = Assert.ContainsSingle(commands.Started).Command;
        var token = command.Environment["PASSWAY_TOOLS_TOKEN"];
        Assert.IsGreaterThanOrEqualTo(32, token.Length);
        Assert.DoesNotContain(token, string.Concat(command.Arguments));
    }

    [TestMethod]
    [DataRow("CLAUDE_CODE_DISABLE_ATTACHMENTS", "1")]
    [DataRow("CLAUDE_CODE_DISABLE_NONSTREAMING_FALLBACK", "1")]
    [DataRow("CLAUDE_CODE_MAX_RETRIES", "0")]
    [DataRow("ENABLE_TOOL_SEARCH", "false")]
    [DataRow("MCP_DISCOVERY_CACHE", "0")]
    public async Task Reply_TurnsOffWhatHasNoArgument(string variable, string expected)
    {
        var commands = new FakeCommandRunner(Init, Text("Oi"), Success);

        await ReplyAsync(commands);

        Assert.AreEqual(expected, Assert.ContainsSingle(commands.Started).Command.Environment[variable]);
    }

    [TestMethod]
    public async Task Reply_SendsTheConversationThroughTheInput()
    {
        var commands = new FakeCommandRunner(Init, Text("Oi"), Success);

        await ReplyAsync(commands);

        var started = Assert.ContainsSingle(commands.Started);
        Assert.AreEqual(TutorTranscript.Build(Prompt), Assert.ContainsSingle(started.Input));
        Assert.IsTrue(started.IsInputClosed);
        Assert.DoesNotContain("Segunda pergunta", string.Concat(started.Command.Arguments));
    }

    [TestMethod]
    public async Task Reply_GivesTheTextInPiecesAndThenTheUsage()
    {
        var commands = new FakeCommandRunner(Init, MessageStart, Text("O item "), Text("troca a regra."), Success);

        var events = await ReplyAsync(commands);

        TutorModelEvent[] expected =
        [
            new TutorModelText("O item "),
            new TutorModelText("troca a regra."),
            new TutorModelUsage("claude-sonnet-5-6-served", InputTokens: 150, CachedInputTokens: 2000, OutputTokens: 30),
        ];
        CollectionAssert.AreEqual(expected, events);
        Assert.IsTrue(Assert.ContainsSingle(commands.Started).IsDisposed);
    }

    [TestMethod]
    public async Task Reply_AfterTheResult_DoesNotWaitForTheProgramToEnd()
    {
        var commands = new FakeCommandRunner(Init, Text("Oi"), Success) { NeverEnds = true };

        var events = await ReplyAsync(commands);

        Assert.IsInstanceOfType<TutorModelUsage>(events[^1]);
        Assert.IsTrue(Assert.ContainsSingle(commands.Started).IsDisposed);
    }

    [TestMethod]
    public async Task Reply_TextBeforeAndAfterALookup_IsSeparatedAndNamesTheSource()
    {
        var commands = new FakeCommandRunner(
            InitWithTools,
            Text("Vou "),
            Text("ver."),
            ToolUse("mcp__passway__get_progress"),
            Text("O item "),
            Text("troca a regra."),
            Success);

        var events = await ReplyAsync(commands, PromptWithTools);

        TutorModelEvent[] expected =
        [
            new TutorModelText("Vou "),
            new TutorModelText("ver."),
            new TutorModelSource(TutorSource.Progress),
            new TutorModelText("\n\nO item "),
            new TutorModelText("troca a regra."),
        ];
        CollectionAssert.AreEqual(expected, events[..^1]);
    }

    [TestMethod]
    public async Task Reply_LookupBeforeAnyText_AddsNoSeparator()
    {
        var commands = new FakeCommandRunner(
            InitWithTools,
            ToolUse("mcp__passway__get_mock_exams"),
            Text("Pronto."),
            Success);

        var events = await ReplyAsync(commands, PromptWithTools);

        TutorModelEvent[] expected =
            [new TutorModelSource(TutorSource.MockExams), new TutorModelText("Pronto.")];
        CollectionAssert.AreEqual(expected, events[..^1]);
    }

    [TestMethod]
    [DataRow("get_progress")]
    [DataRow("mcp__other__get_progress")]
    [DataRow("mcp__passway__delete_all")]
    public async Task Reply_UnknownTool_NamesNoSource(string name)
    {
        var commands = new FakeCommandRunner(InitWithTools, ToolUse(name), Text("Pronto."), Success);

        var events = await ReplyAsync(commands, PromptWithTools);

        Assert.IsEmpty(events.OfType<TutorModelSource>());
    }

    [TestMethod]
    public async Task Reply_EventsItDoesNotKnow_AreIgnored()
    {
        var commands = new FakeCommandRunner(
            "Not an event",
            "[]",
            "{}",
            """{"type":"system","subtype":"status","error":{"code":1}}""",
            Init,
            """{"type":"something_new","event":"text"}""",
            """{"type":"rate_limit_event","rate_limit_info":{"status":"allowed_warning"}}""",
            """{"type":"stream_event","event":{"type":"content_block_start","content_block":{"type":"thinking"}}}""",
            """{"type":"stream_event","event":{"type":"content_block_delta","delta":{"type":"thinking_delta","thinking":"Hum"}}}""",
            Text("Oi"),
            """{"type":"assistant","message":{"content":[{"type":"text","text":"Oi"}]}}""",
            """{"type":"stream_event","event":{"type":"message_stop"}}""",
            Success);

        var events = await ReplyAsync(commands);

        Assert.AreEqual("Oi", string.Concat(events.OfType<TutorModelText>().Select(text => text.Text)));
    }

    [TestMethod]
    [DataRow("""{"type":"system","subtype":"init","mcp_servers":[],"apiKeySource":"ANTHROPIC_API_KEY"}""")]
    [DataRow("""{"type":"system","subtype":"init","mcp_servers":[],"apiKeySource":"/login managed key"}""")]
    [DataRow("""{"type":"system","subtype":"init","mcp_servers":[]}""")]
    public async Task Reply_ProgramWouldUseAnApiKey_StopsBeforeAnyText(string init)
    {
        var commands = new FakeCommandRunner(init, Text("Oi"), Success);

        await AssertFailsAsync(commands, TutorFailure.AccountNotConnected);
    }

    [TestMethod]
    public async Task Reply_TextBeforeTheLoginIsKnown_StopsBeforeAnyText()
    {
        var commands = new FakeCommandRunner(Text("Oi"), Init, Success);

        await AssertFailsAsync(commands, TutorFailure.Interrupted);
    }

    [TestMethod]
    [DataRow("""[{"name":"passway","status":"failed"}]""")]
    [DataRow("""[{"name":"passway","status":"pending"}]""")]
    [DataRow("""[{"name":"other","status":"connected"}]""")]
    [DataRow("[]")]
    public async Task Reply_LookupsAreNotConnected_IsInterrupted(string servers)
    {
        var init = $$"""{"type":"system","subtype":"init","mcp_servers":{{servers}},"apiKeySource":"none"}""";
        var commands = new FakeCommandRunner(init, Text("Oi"), Success);

        await AssertFailsAsync(commands, TutorFailure.Interrupted, PromptWithTools);
    }

    [TestMethod]
    [DataRow("authentication_failed", TutorFailure.AccountNotConnected)]
    [DataRow("oauth_org_not_allowed", TutorFailure.AccountNotConnected)]
    [DataRow("rate_limit", TutorFailure.UsageLimit)]
    [DataRow("billing_error", TutorFailure.UsageLimit)]
    [DataRow("server_error", TutorFailure.Interrupted)]
    public async Task Reply_ProviderRefuses_SaysWhy(string error, TutorFailure expected)
    {
        var commands = new FakeCommandRunner(
            Init,
            $$"""{"type":"assistant","message":{"content":[]},"error":"{{error}}"}""",
            """{"type":"result","subtype":"success","is_error":true,"result":"Failed","stop_reason":"stop_sequence"}""");

        await AssertFailsAsync(commands, expected);
    }

    [TestMethod]
    [DataRow("""{"type":"system","subtype":"api_retry","attempt":1,"error_status":429,"error":"rate_limit"}""")]
    [DataRow("""{"type":"system","subtype":"api_retry","attempt":1,"error_status":402,"error":"billing_error"}""")]
    [DataRow("""{"type":"rate_limit_event","rate_limit_info":{"status":"rejected"}}""")]
    public async Task Reply_UsageLimitReached_DoesNotWaitForTheProgramToTryAgain(string limit)
    {
        var commands = new FakeCommandRunner(Init, limit) { NeverEnds = true };

        await AssertFailsAsync(commands, TutorFailure.UsageLimit);
    }

    [TestMethod]
    [DataRow("success", "refusal", false, TutorFailure.Declined)]
    [DataRow("success", "refusal", true, TutorFailure.Declined)]
    [DataRow("success", "max_tokens", false, TutorFailure.Interrupted)]
    [DataRow("success", "end_turn", true, TutorFailure.Interrupted)]
    [DataRow("error_max_turns", "tool_use", false, TutorFailure.Interrupted)]
    public async Task Reply_StoppedEarly_ThrowsAfterTheUsage(
        string subtype,
        string stopReason,
        bool isError,
        TutorFailure expected)
    {
        var commands = new FakeCommandRunner(Init, Text("Oi"), Result(subtype, stopReason, isError));
        var events = new List<TutorModelEvent>();

        var exception = await Assert.ThrowsExactlyAsync<TutorModelException>(
            () => ReplyAsync(commands, events: events));

        Assert.AreEqual(expected, exception.Failure);
        Assert.IsInstanceOfType<TutorModelUsage>(events[^1]);
        Assert.IsTrue(Assert.ContainsSingle(commands.Started).IsDisposed);
    }

    [TestMethod]
    public async Task Reply_ProgramEndsWithoutAResult_IsInterrupted()
    {
        var commands = new FakeCommandRunner(Init) { ExitCode = 1 };

        await AssertFailsAsync(commands, TutorFailure.Interrupted);
    }

    [TestMethod]
    public async Task Reply_Cancelled_StopsTheProgram()
    {
        using var cancellation = new CancellationTokenSource();
        var commands = new FakeCommandRunner(Init, Text("Oi")) { NeverEnds = true };
        await using var factory = new WebApplicationFactory<Program>();
        await using var api = commands.CreateApi(factory);
        var tutor = api.Services.GetRequiredKeyedService<ITutorModel>(AiProvider.Claude);

        await Assert.ThrowsAsync<OperationCanceledException>(async () =>
        {
            await foreach (var _ in tutor.ReplyAsync(Prompt, cancellation.Token))
            {
                await cancellation.CancelAsync();
            }
        });

        Assert.IsTrue(Assert.ContainsSingle(commands.Started).IsDisposed);
    }

    [TestMethod]
    public async Task Reply_ToolWithoutASource_GivesNoSource()
    {
        var commands = new FakeCommandRunner(
            InitWithTools, ToolUse("mcp__passway__propose_day_off"), Text("Pronto."), Success);

        var events = await ReplyAsync(
            commands, Prompt with { Tools = [CreateTool("propose_day_off", source: null)] });

        Assert.IsEmpty(events.OfType<TutorModelSource>());
        Assert.AreEqual("Pronto.", Assert.ContainsSingle(events.OfType<TutorModelText>()).Text);
    }

    [TestMethod]
    public async Task Reply_WebSearch_TurnsOnOnlyTheWebToolsAndBlocksFgv()
    {
        var commands = new FakeCommandRunner(Init, Text("Oi"), Success);

        await ReplyAsync(commands, Prompt with { CanSearchWeb = true });

        var arguments = Assert.ContainsSingle(commands.Started).Command.Arguments.ToList();
        Assert.AreEqual("WebSearch,WebFetch", arguments[arguments.IndexOf("--tools") + 1]);
        Assert.AreEqual("12", arguments[arguments.IndexOf("--max-turns") + 1]);
        CollectionAssert.AreEqual(
            new[]
            {
                "--allowedTools", "WebSearch,WebFetch",
                "--disallowedTools", "WebFetch(domain:fgv.br),WebFetch(domain:*.fgv.br)",
            },
            arguments.TakeLast(4).ToArray());
        Assert.DoesNotContain("--mcp-config", arguments);
    }

    [TestMethod]
    public async Task Reply_WebSearch_GivesThePagesOfTheResultsOnly()
    {
        var commands = new FakeCommandRunner(
            Init,
            WebToolUse("WebSearch", "search-1"),
            WebResult("search-1", """Links: [{"title":"Um https://fora.example.com","url":"https://a.example.com/concursos-abertos?x=1&y=2"},{"title":"Dois","url":"https://b.example.com/2"}]"""),
            WebToolUse("WebFetch", "fetch-1"),
            WebResult("fetch-1", """{"url":"https://c.example.com/3"}"""),
            Text("{}"),
            Success);

        var events = await ReplyAsync(commands, Prompt with { CanSearchWeb = true });

        CollectionAssert.AreEqual(
            new[] { "https://a.example.com/concursos-abertos?x=1&y=2", "https://b.example.com/2" },
            Assert.ContainsSingle(events.OfType<TutorModelPages>()).Urls.ToArray());
    }

    [TestMethod]
    public async Task Reply_WithTools_WaitsForALookupThatSearchesTheWeb()
    {
        var commands = new FakeCommandRunner(InitWithTools, Text("Oi"), Success);

        await ReplyAsync(commands, PromptWithTools);

        Assert.AreEqual("200000", Assert.ContainsSingle(commands.Started).Command.Environment["MCP_TOOL_TIMEOUT"]);
    }

    private static string WebToolUse(string name, string id) =>
        $$$"""{"type":"stream_event","event":{"type":"content_block_start","content_block":{"type":"tool_use","id":"{{{id}}}","name":"{{{name}}}"} }}""";

    private static string WebResult(string id, string content) =>
        $$$"""{"type":"user","message":{"role":"user","content":[{"type":"tool_result","tool_use_id":"{{{id}}}","content":{{{JsonSerializer.Serialize(content)}}}}]}}""";

    private static string Text(string text) =>
        $$$"""{"type":"stream_event","event":{"type":"content_block_delta","delta":{"type":"text_delta","text":"{{{text}}}"} }}""";

    private static string ToolUse(string name) =>
        $$$"""{"type":"stream_event","event":{"type":"content_block_start","content_block":{"type":"tool_use","name":"{{{name}}}"} }}""";

    private static string Result(string subtype = "success", string stopReason = "end_turn", bool isError = false) =>
        $$$"""{"type":"result","subtype":"{{{subtype}}}","is_error":{{{(isError ? "true" : "false")}}},"stop_reason":"{{{stopReason}}}","usage":{"input_tokens":100,"cache_creation_input_tokens":50,"cache_read_input_tokens":2000,"output_tokens":30}}""";

    private static TutorTool CreateTool(string name, TutorSource? source) =>
        new(name, "Acertos", source, [], (_, _) => Task.FromResult("resultado"));

    private async Task AssertFailsAsync(
        FakeCommandRunner commands,
        TutorFailure expected,
        TutorPrompt? prompt = null)
    {
        var events = new List<TutorModelEvent>();

        var exception = await Assert.ThrowsExactlyAsync<TutorModelException>(
            () => ReplyAsync(commands, prompt, events));

        Assert.AreEqual(expected, exception.Failure);
        Assert.IsEmpty(events);
        Assert.IsTrue(Assert.ContainsSingle(commands.Started).IsDisposed);
    }

    private async Task<List<TutorModelEvent>> ReplyAsync(
        FakeCommandRunner commands,
        TutorPrompt? prompt = null,
        List<TutorModelEvent>? events = null)
    {
        await using var factory = new WebApplicationFactory<Program>();
        await using var api = commands.CreateApi(factory);
        var tutor = api.Services.GetRequiredKeyedService<ITutorModel>(AiProvider.Claude);

        events ??= [];
        await foreach (var item in tutor.ReplyAsync(prompt ?? Prompt, testContext.CancellationToken))
        {
            events.Add(item);
        }

        return events;
    }
}
