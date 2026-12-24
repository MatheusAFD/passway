using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Passway.Api.Tutor;
using Passway.Data.Entities;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class AnthropicTutorModelTests(TestContext testContext)
{
    private static readonly TutorPrompt Prompt = new(
        "Instruções",
        "<questao>Enunciado</questao>",
        [new("Primeira pergunta", "Primeira resposta")],
        "Segunda pergunta");

    private CancellationToken Token => testContext.CancellationToken;

    [TestMethod]
    public async Task Reply_SendsTheConversationInOrder()
    {
        using var handler = new RecordingHandler(HttpStatusCode.OK, CreateStream("end_turn"));

        await ReplyAsync(handler);

        Assert.AreEqual("api.anthropic.com", handler.Request!.RequestUri!.Host);
        Assert.AreEqual("Bearer test-key", handler.Request.Headers.Authorization!.ToString());
        Assert.AreEqual("server-side-fallback-2026-07-01", handler.Request.Headers.GetValues("anthropic-beta").Single());
        using var body = JsonDocument.Parse(handler.Body!);
        var root = body.RootElement;
        Assert.AreEqual("claude-sonnet-5-6", root.GetProperty("model").GetString());
        Assert.AreEqual("low", root.GetProperty("output_config").GetProperty("effort").GetString());
        Assert.AreEqual(4096, root.GetProperty("max_tokens").GetInt32());
        Assert.AreEqual("default", root.GetProperty("fallbacks").GetString());
        Assert.AreEqual("Instruções", root.GetProperty("system").GetString());
        var messages = root.GetProperty("messages").EnumerateArray().ToList();
        CollectionAssert.AreEqual(
            new[] { "user", "assistant", "user" },
            messages.Select(message => message.GetProperty("role").GetString()).ToArray());
        CollectionAssert.AreEqual(
            new[] { "<questao>Enunciado</questao>", "Primeira pergunta" },
            messages[0].GetProperty("content").EnumerateArray()
                .Select(block => block.GetProperty("text").GetString())
                .ToArray());
        Assert.AreEqual("Primeira resposta", messages[1].GetProperty("content").GetString());
        Assert.AreEqual("Segunda pergunta", messages[2].GetProperty("content").GetString());
    }

    [TestMethod]
    public async Task Reply_FirstMessage_GoesWithTheQuestion()
    {
        using var handler = new RecordingHandler(HttpStatusCode.OK, CreateStream("end_turn"));

        await ReplyAsync(handler, Prompt with { History = [] });

        using var body = JsonDocument.Parse(handler.Body!);
        var message = Assert.ContainsSingle(body.RootElement.GetProperty("messages").EnumerateArray());
        Assert.AreEqual("Segunda pergunta", message.GetProperty("content")[1].GetProperty("text").GetString());
    }

    [TestMethod]
    public async Task Reply_LongAnswerExpected_AsksForMoreRoom()
    {
        using var handler = new RecordingHandler(HttpStatusCode.OK, CreateStream("end_turn"));

        await ReplyAsync(handler, Prompt with { MaxReplyTokens = 16_000 });

        using var body = JsonDocument.Parse(handler.Body!);
        Assert.AreEqual(16_000, body.RootElement.GetProperty("max_tokens").GetInt32());
    }

    [TestMethod]
    public async Task Reply_HaikuModel_AsksForNoFallback()
    {
        using var handler = new RecordingHandler(HttpStatusCode.OK, CreateStream("end_turn"));

        await ReplyAsync(handler, model: "claude-haiku-5-5");

        using var body = JsonDocument.Parse(handler.Body!);
        Assert.AreEqual("claude-haiku-5-5", body.RootElement.GetProperty("model").GetString());
        Assert.IsFalse(body.RootElement.TryGetProperty("fallbacks", out _));
        Assert.IsFalse(handler.Request!.Headers.Contains("anthropic-beta"));
    }

    [TestMethod]
    public async Task Reply_GivesTheTextInPiecesAndThenTheUsage()
    {
        using var handler = new RecordingHandler(HttpStatusCode.OK, CreateStream("end_turn"));

        var events = await ReplyAsync(handler);

        TutorModelEvent[] expected =
        [
            new TutorModelText("O item "),
            new TutorModelText("troca a regra."),
            new TutorModelUsage("claude-sonnet-5-6", InputTokens: 900, CachedInputTokens: 0, OutputTokens: 120),
        ];
        CollectionAssert.AreEqual(expected, events);
    }

    [TestMethod]
    [DataRow("refusal", TutorFailure.Declined)]
    [DataRow("max_tokens", TutorFailure.Interrupted)]
    public async Task Reply_StoppedEarly_ThrowsAfterTheUsage(string stopReason, TutorFailure expected)
    {
        using var handler = new RecordingHandler(HttpStatusCode.OK, CreateStream(stopReason));
        var events = new List<TutorModelEvent>();

        var exception = await Assert.ThrowsExactlyAsync<TutorModelException>(
            () => ReplyAsync(handler, events: events));

        Assert.AreEqual(expected, exception.Failure);
        Assert.IsInstanceOfType<TutorModelUsage>(events[^1]);
    }

    [TestMethod]
    public async Task Reply_StreamCutInTheMiddle_Throws()
    {
        var stream = CreateStream("end_turn");
        var end = stream.IndexOf("event: message_delta", StringComparison.Ordinal);
        using var handler = new RecordingHandler(HttpStatusCode.OK, stream[..end]);

        await Assert.ThrowsAsync<Exception>(() => ReplyAsync(handler));
    }

    [TestMethod]
    [DataRow(HttpStatusCode.Unauthorized)]
    [DataRow(HttpStatusCode.TooManyRequests)]
    [DataRow((HttpStatusCode)529)]
    public async Task Reply_ProviderRefuses_ThrowsAfterASingleRequest(HttpStatusCode status)
    {
        using var handler = new RecordingHandler(
            status,
            """{"type":"error","error":{"type":"api_error","message":"Falhou"}}""")
        {
            MediaType = "application/json",
        };

        await Assert.ThrowsAsync<Exception>(() => ReplyAsync(handler));

        Assert.AreEqual(1, handler.Requests);
    }

    [TestMethod]
    public async Task Reply_NetworkIsDown_ThrowsAfterASingleRequest()
    {
        using var handler = new RecordingHandler(HttpStatusCode.OK, string.Empty)
        {
            OnRequest = () => throw new HttpRequestException("Sem rede"),
        };

        await Assert.ThrowsAsync<Exception>(() => ReplyAsync(handler));

        Assert.AreEqual(1, handler.Requests);
    }

    [TestMethod]
    public async Task Reply_Cancelled_ThrowsOperationCanceled()
    {
        using var cancellation = new CancellationTokenSource();
        using var handler = new RecordingHandler(HttpStatusCode.OK, CreateStream("end_turn"))
        {
            OnRequest = cancellation.Cancel,
        };

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => ReplyAsync(handler, cancellationToken: cancellation.Token));
    }

    [TestMethod]
    public async Task Reply_WithoutTools_SendsNoToolsAndNoCacheMark()
    {
        using var handler = new RecordingHandler(HttpStatusCode.OK, CreateStream("end_turn"));

        await ReplyAsync(handler);

        using var body = JsonDocument.Parse(handler.Body!);
        foreach (var name in new[] { "tools", "tool_choice", "cache_control" })
        {
            Assert.IsFalse(body.RootElement.TryGetProperty(name, out _), name);
        }
    }

    [TestMethod]
    public async Task Reply_AsksForATool_RunsItAndSendsTheResultBack()
    {
        var inputs = new List<string?>();
        using var handler = new RecordingHandler(
            HttpStatusCode.OK,
            CreateToolStream(ToolUse("toolu_1", "get_progress", """{"topic":"crase"}""")),
            CreateStream("end_turn"));

        var events = await ReplyAsync(handler, CreatePromptWithTools(inputs));

        CollectionAssert.AreEqual(new[] { "crase" }, inputs);
        TutorModelEvent[] expected =
        [
            new TutorModelUsage("claude-sonnet-5-6", InputTokens: 150, CachedInputTokens: 2000, OutputTokens: 30),
            new TutorModelSource(TutorSource.Progress),
            new TutorModelText("O item "),
            new TutorModelText("troca a regra."),
            new TutorModelUsage("claude-sonnet-5-6", InputTokens: 1050, CachedInputTokens: 2000, OutputTokens: 150),
        ];
        CollectionAssert.AreEqual(expected, events);
        var messages = ReadMessages(handler.Bodies[1]);
        Assert.HasCount(3, messages);
        var echo = messages[1].GetProperty("content");
        Assert.AreEqual("assistant", messages[1].GetProperty("role").GetString());
        Assert.AreEqual("thinking", echo[0].GetProperty("type").GetString());
        Assert.AreEqual("abc", echo[0].GetProperty("signature").GetString());
        Assert.AreEqual("toolu_1", echo[1].GetProperty("id").GetString());
        Assert.AreEqual("crase", echo[1].GetProperty("input").GetProperty("topic").GetString());
        var result = messages[2].GetProperty("content")[0];
        Assert.AreEqual("tool_result", result.GetProperty("type").GetString());
        Assert.AreEqual("toolu_1", result.GetProperty("tool_use_id").GetString());
        Assert.AreEqual("resultado de get_progress", result.GetProperty("content").GetString());
        Assert.IsFalse(result.GetProperty("is_error").GetBoolean());
    }

    [TestMethod]
    public async Task Reply_WithTools_DescribesThemAndMarksTheCache()
    {
        using var handler = new RecordingHandler(HttpStatusCode.OK, CreateStream("end_turn"));

        await ReplyAsync(handler, CreatePromptWithTools([]));

        using var body = JsonDocument.Parse(handler.Body!);
        var root = body.RootElement;
        var tool = root.GetProperty("tools")[0];
        Assert.AreEqual("get_progress", tool.GetProperty("name").GetString());
        Assert.AreEqual("Acertos", tool.GetProperty("description").GetString());
        var schema = tool.GetProperty("input_schema");
        Assert.AreEqual("object", schema.GetProperty("type").GetString());
        Assert.AreEqual("string", schema.GetProperty("properties").GetProperty("topic").GetProperty("type").GetString());
        Assert.AreEqual("auto", root.GetProperty("tool_choice").GetProperty("type").GetString());
        Assert.AreEqual("Instruções", root.GetProperty("system")[0].GetProperty("text").GetString());
        Assert.AreEqual(
            "ephemeral",
            root.GetProperty("system")[0].GetProperty("cache_control").GetProperty("type").GetString());
        Assert.AreEqual("ephemeral", root.GetProperty("cache_control").GetProperty("type").GetString());
        Assert.AreEqual("Segunda pergunta", ReadMessages(handler.Body!)[0].GetProperty("content").GetString());
    }

    [TestMethod]
    public async Task Reply_AsksForTwoToolsAndOneIsUnknown_AnswersBothInOneMessage()
    {
        using var handler = new RecordingHandler(
            HttpStatusCode.OK,
            CreateToolStream(ToolUse("toolu_1", "delete_all", "{}"), ToolUse("toolu_2", "get_mock_exams", "{}")),
            CreateStream("end_turn"));

        var events = await ReplyAsync(handler, CreatePromptWithTools([]));

        var results = ReadMessages(handler.Bodies[1])[2].GetProperty("content");
        Assert.AreEqual(2, results.GetArrayLength());
        Assert.IsTrue(results[0].GetProperty("is_error").GetBoolean());
        Assert.AreEqual("toolu_2", results[1].GetProperty("tool_use_id").GetString());
        Assert.AreEqual("resultado de get_mock_exams", results[1].GetProperty("content").GetString());
        Assert.AreEqual(
            new TutorModelSource(TutorSource.MockExams),
            Assert.ContainsSingle(events.OfType<TutorModelSource>()));
    }

    [TestMethod]
    public async Task Reply_NeverStopsAskingForTools_IsStoppedAfterFourCalls()
    {
        using var handler = new RecordingHandler(
            HttpStatusCode.OK,
            CreateToolStream(ToolUse("toolu_1", "get_progress", "{}")));

        var exception = await Assert.ThrowsExactlyAsync<TutorModelException>(
            () => ReplyAsync(handler, CreatePromptWithTools([])));

        Assert.AreEqual(TutorFailure.Interrupted, exception.Failure);
        CollectionAssert.AreEqual(
            new[] { "auto", "auto", "auto", "none" },
            handler.Bodies.Select(ReadToolChoice).ToArray());
    }

    [TestMethod]
    public async Task Reply_ModelSwitchedInTheMiddle_SendsBackOnlyTheTextFromBefore()
    {
        using var handler = new RecordingHandler(
            HttpStatusCode.OK,
            CreateToolStream(
                """{"type":"text","text":"Vou ver."}""",
                ToolUse("toolu_old", "get_progress", "{}"),
                """{"type":"fallback","from":{"model":"claude-sonnet-5-6"},"to":{"model":"claude-sonnet-5"}}""",
                ToolUse("toolu_new", "get_mock_exams", "{}")),
            CreateStream("end_turn"));

        await ReplyAsync(handler, CreatePromptWithTools([]));

        var messages = ReadMessages(handler.Bodies[1]);
        CollectionAssert.AreEqual(
            new[] { "text", "fallback", "tool_use" },
            messages[1].GetProperty("content").EnumerateArray()
                .Select(block => block.GetProperty("type").GetString())
                .ToArray());
        var result = Assert.ContainsSingle(messages[2].GetProperty("content").EnumerateArray());
        Assert.AreEqual("toolu_new", result.GetProperty("tool_use_id").GetString());
    }

    [TestMethod]
    public async Task Reply_ToolWithoutASource_RunsAndGivesNoSource()
    {
        var inputs = new List<string?>();
        var prompt = CreatePromptWithTools(inputs);
        using var handler = new RecordingHandler(
            HttpStatusCode.OK,
            CreateToolStream(ToolUse("toolu_1", "get_progress", """{"topic":"crase"}""")),
            CreateStream("end_turn"));

        var events = await ReplyAsync(handler, prompt with { Tools = [prompt.Tools[0] with { Source = null }] });

        Assert.AreEqual("crase", Assert.ContainsSingle(inputs));
        Assert.IsEmpty(events.OfType<TutorModelSource>());
    }

    [TestMethod]
    public async Task Reply_TextBeforeAndAfterATool_IsSeparated()
    {
        const string Block = """
            event: content_block_delta
            data: {"type":"content_block_delta","index":1,"delta":{"type":"text_delta","text":"Vou ver."}}


            """;
        var stream = CreateToolStream("""{"type":"text","text":""}""", ToolUse("toolu_1", "get_progress", "{}"));
        var end = stream.IndexOf("event: content_block_stop\ndata: {\"type\":\"content_block_stop\",\"index\":1 }", StringComparison.Ordinal);
        using var handler = new RecordingHandler(
            HttpStatusCode.OK,
            stream.Insert(end, Block),
            CreateStream("end_turn"));

        var events = await ReplyAsync(handler, CreatePromptWithTools([]));

        Assert.AreEqual(
            "Vou ver.\n\nO item troca a regra.",
            string.Concat(events.OfType<TutorModelText>().Select(text => text.Text)));
    }

    private static TutorPrompt CreatePromptWithTools(List<string?> inputs)
    {
        return Prompt with
        {
            QuestionContext = null,
            History = [],
            Tools = [Create("get_progress", TutorSource.Progress), Create("get_mock_exams", TutorSource.MockExams)],
        };

        TutorTool Create(string name, TutorSource source) => new(
            name,
            "Acertos",
            source,
            [new("topic", "string", "Assunto")],
            (input, _) =>
            {
                inputs.Add(input.GetString("topic"));
                return Task.FromResult($"resultado de {name}");
            });
    }

    private static string ToolUse(string id, string name, string input) =>
        $$"""{"type":"tool_use","id":"{{id}}","name":"{{name}}","input":{{input}},"caller":{"type":"direct"} }""";

    private static string CreateToolStream(params string[] blocks)
    {
        string[] allBlocks = ["""{"type":"thinking","thinking":"","signature":"abc"}""", .. blocks];
        var stream = new StringBuilder("""
            event: message_start
            data: {"type":"message_start","message":{"id":"msg_1","type":"message","role":"assistant","model":"claude-sonnet-5-6","content":[],"stop_reason":null,"stop_sequence":null,"usage":{"input_tokens":100,"cache_creation_input_tokens":50,"cache_read_input_tokens":2000,"output_tokens":1}}}


            """);
        foreach (var (index, block) in allBlocks.Index())
        {
            stream.Append(CultureInfo.InvariantCulture, $$"""
                event: content_block_start
                data: {"type":"content_block_start","index":{{index}},"content_block":{{block}} }

                event: content_block_stop
                data: {"type":"content_block_stop","index":{{index}} }


                """);
        }

        return stream.Append("""
            event: message_delta
            data: {"type":"message_delta","delta":{"stop_reason":"tool_use","stop_sequence":null},"usage":{"output_tokens":30}}

            event: message_stop
            data: {"type":"message_stop"}


            """).ToString();
    }

    private static List<JsonElement> ReadMessages(string body) =>
        [.. JsonDocument.Parse(body).RootElement.GetProperty("messages").EnumerateArray()];

    private static string? ReadToolChoice(string body) =>
        JsonDocument.Parse(body).RootElement.GetProperty("tool_choice").GetProperty("type").GetString();

    private static string CreateStream(string stopReason) => """
        event: message_start
        data: {"type":"message_start","message":{"id":"msg_1","type":"message","role":"assistant","model":"claude-sonnet-5-6","content":[],"stop_reason":null,"stop_sequence":null,"usage":{"input_tokens":900,"output_tokens":1}}}

        event: content_block_start
        data: {"type":"content_block_start","index":0,"content_block":{"type":"thinking","thinking":"","signature":""}}

        event: content_block_delta
        data: {"type":"content_block_delta","index":0,"delta":{"type":"signature_delta","signature":"abc"}}

        event: content_block_stop
        data: {"type":"content_block_stop","index":0}

        event: content_block_start
        data: {"type":"content_block_start","index":1,"content_block":{"type":"text","text":""}}

        event: content_block_delta
        data: {"type":"content_block_delta","index":1,"delta":{"type":"text_delta","text":"O item "}}

        event: content_block_delta
        data: {"type":"content_block_delta","index":1,"delta":{"type":"text_delta","text":"troca a regra."}}

        event: content_block_stop
        data: {"type":"content_block_stop","index":1}

        event: message_delta
        data: {"type":"message_delta","delta":{"stop_reason":"STOP_REASON","stop_sequence":null},"usage":{"output_tokens":120}}

        event: message_stop
        data: {"type":"message_stop"}


        """.Replace("STOP_REASON", stopReason, StringComparison.Ordinal);

    private async Task<List<TutorModelEvent>> ReplyAsync(
        RecordingHandler handler,
        TutorPrompt? prompt = null,
        string? model = null,
        List<TutorModelEvent>? events = null,
        CancellationToken? cancellationToken = null)
    {
        await using var factory = new WebApplicationFactory<Program>();
        await using var api = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:Default", "Host=localhost;Database=never-opened");
            builder.UseSetting("AllowedOrigins:0", ApiFactory.WebOrigin);
            builder.UseSetting("Auth:WebBaseUrl", ApiFactory.WebOrigin);
            builder.UseSetting("Email:From", "Passway <passway@example.com>");
            builder.UseSetting("Email:ResendApiKey", "test-key");
            builder.UseSetting("Tutor:AnthropicApiKey", "test-key");
            if (model is not null)
            {
                builder.UseSetting("Tutor:Model", model);
            }

            builder.ConfigureTestServices(services => services.ConfigureHttpClientDefaults(
                client => client.ConfigurePrimaryHttpMessageHandler(() => handler)));
        });
        await using var scope = api.Services.CreateAsyncScope();
        var tutor = scope.ServiceProvider.GetRequiredService<ITutorModel>();

        events ??= [];
        await foreach (var item in tutor.ReplyAsync(prompt ?? Prompt, cancellationToken ?? Token))
        {
            events.Add(item);
        }

        return events;
    }

    private sealed class RecordingHandler(HttpStatusCode status, params string[] replies) : HttpMessageHandler
    {
        public string MediaType { get; init; } = "text/event-stream";

        public List<string> Bodies { get; } = [];

        public HttpRequestMessage? Request { get; private set; }

        public string? Body => Bodies.LastOrDefault();

        public int Requests { get; private set; }

        public Action? OnRequest { get; set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Requests++;
            Request = request;
            Bodies.Add(await request.Content!.ReadAsStringAsync(cancellationToken));
            OnRequest?.Invoke();
            cancellationToken.ThrowIfCancellationRequested();
            return new HttpResponseMessage(status)
            {
                Content = new StringContent(
                    replies[Math.Min(Requests, replies.Length) - 1],
                    Encoding.UTF8,
                    MediaType),
            };
        }
    }
}
