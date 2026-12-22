using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Passway.Api.Tutor;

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
            new TutorModelUsage("claude-sonnet-5-6", InputTokens: 900, OutputTokens: 120),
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
            """{"type":"error","error":{"type":"api_error","message":"Falhou"}}""",
            "application/json");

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

    private sealed class RecordingHandler(HttpStatusCode status, string body, string mediaType = "text/event-stream")
        : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        public string? Body { get; private set; }

        public int Requests { get; private set; }

        public Action? OnRequest { get; set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Requests++;
            Request = request;
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            OnRequest?.Invoke();
            cancellationToken.ThrowIfCancellationRequested();
            return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, mediaType) };
        }
    }
}
