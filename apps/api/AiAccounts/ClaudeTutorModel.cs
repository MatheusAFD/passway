using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using Passway.Api.Tutor;
using Passway.Data.Entities;

namespace Passway.Api.AiAccounts;

internal sealed partial class ClaudeTutorModel(
    ICommandRunner commands,
    TutorToolSessions toolSessions,
    IOptions<TutorOptions> options) : ITutorModel
{
    private const string TokenVariable = "PASSWAY_TOOLS_TOKEN";

    private const string ToolTimeoutVariable = "MCP_TOOL_TIMEOUT";

    private const string ToolTimeoutMilliseconds = "200000";

    private const string WebSearchTool = "WebSearch";

    private const string WebTools = $"{WebSearchTool},WebFetch";

    private const string ToolPrefix = $"mcp__{TutorToolSession.ServerName}__";

    public async IAsyncEnumerable<TutorModelEvent> ReplyAsync(
        TutorPrompt prompt,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using var session = prompt.Tools.Count == 0 ? null : toolSessions.Open(prompt.Tools);
        await using var command = commands.Start(CreateCommand(prompt, session));
        await command.WriteLineAsync(TutorTranscript.Build(prompt), cancellationToken);
        command.CloseInput();

        var reader = new EventReader(prompt, options.Value.Model);
        await foreach (var line in command.ReadLinesAsync(cancellationToken))
        {
            foreach (var modelEvent in reader.Read(line))
            {
                yield return modelEvent;
            }

            if (reader.IsFinished)
            {
                yield break;
            }
        }

        throw new TutorModelException(TutorFailure.Interrupted);
    }

    private Command CreateCommand(TutorPrompt prompt, TutorToolSession? session)
    {
        var environment = new Dictionary<string, string>
        {
            ["CLAUDE_CODE_DISABLE_ATTACHMENTS"] = "1",
            ["CLAUDE_CODE_DISABLE_NONSTREAMING_FALLBACK"] = "1",
            ["CLAUDE_CODE_MAX_RETRIES"] = "0",
            ["ENABLE_TOOL_SEARCH"] = "false",
            ["MCP_DISCOVERY_CACHE"] = "0",
        };
        var arguments = CreateArguments(prompt);
        if (prompt.CanSearchWeb)
        {
            arguments.AddRange(CreateWebArguments());
        }

        if (session is not null)
        {
            environment[TokenVariable] = session.Token;
            environment[ToolTimeoutVariable] = ToolTimeoutMilliseconds;
            arguments.AddRange(CreateToolArguments(prompt.Tools));
        }

        return new Command("claude", arguments) { Environment = environment };
    }

    private List<string> CreateArguments(TutorPrompt prompt) =>
    [
        "-p",
        "--model", options.Value.Model,
        "--system-prompt", prompt.Instructions,
        "--tools", prompt.CanSearchWeb ? WebTools : "",
        "--setting-sources", "",
        "--strict-mcp-config",
        "--disable-slash-commands",
        "--no-session-persistence",
        "--max-turns", prompt.CanSearchWeb ? "12" : "5",
        "--effort", "low",
        "--permission-mode", "dontAsk",
        "--output-format", "stream-json",
        "--include-partial-messages",
        "--verbose",
    ];

    private static string[] CreateWebArguments() =>
    [
        "--allowedTools", WebTools,
        "--disallowedTools",
        $"WebFetch(domain:{WebSearchRules.ForbiddenDomain}),WebFetch(domain:*.{WebSearchRules.ForbiddenDomain})",
    ];

    private string[] CreateToolArguments(IReadOnlyList<TutorTool> tools) =>
    [
        "--mcp-config", CreateServerConfig(),
        "--allowedTools", string.Join(',', tools.Select(tool => ToolPrefix + tool.Name)),
    ];

    private string CreateServerConfig() => JsonSerializer.Serialize(new
    {
        mcpServers = new Dictionary<string, object>
        {
            [TutorToolSession.ServerName] = new
            {
                type = "http",
                url = options.Value.ToolsUrl,
                headers = new { Authorization = $"Bearer ${{{TokenVariable}}}" },
            },
        },
    });

    private sealed partial class EventReader(TutorPrompt prompt, string requestedModel)
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        };

        private readonly HashSet<string> _webSearches = [];

        private string _model = requestedModel;

        private bool _isLoginChecked;

        private bool _hasText;

        private bool _needsSeparator;

        public bool IsFinished { get; private set; }

        public IEnumerable<TutorModelEvent> Read(string line)
        {
            var json = Parse(line);
            switch (GetText(json, "type"), GetText(json, "subtype"))
            {
                case ("system", "init"):
                    CheckStart(json.Deserialize<StartEvent>(JsonOptions)!);
                    return [];
                case ("system", "api_retry") or ("assistant", _):
                    ThrowIfRefused(GetText(json, "error"));
                    return [];
                case ("rate_limit_event", _):
                    CheckLimit(json.Deserialize<LimitEvent>(JsonOptions)!);
                    return [];
                case ("stream_event", _):
                    return ReadStream(json.Deserialize<StreamEvent>(JsonOptions)!.Event);
                case ("user", _):
                    return ReadPages(json);
                case ("result", _):
                    return ReadResult(json.Deserialize<ResultEvent>(JsonOptions)!);
                default:
                    return [];
            }
        }

        private static JsonElement Parse(string line)
        {
            try
            {
                return JsonElement.Parse(line);
            }
            catch (JsonException)
            {
                return default;
            }
        }

        private static string? GetText(JsonElement json, string name) =>
            json.ValueKind == JsonValueKind.Object
            && json.TryGetProperty(name, out var value)
            && value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;

        private static void ThrowIfRefused(string? error)
        {
            switch (error)
            {
                case "authentication_failed" or "oauth_org_not_allowed":
                    throw new TutorModelException(TutorFailure.AccountNotConnected);
                case "rate_limit" or "billing_error":
                    throw new TutorModelException(TutorFailure.UsageLimit);
            }
        }

        private static void CheckLimit(LimitEvent limit)
        {
            if (limit.RateLimitInfo?.Status == "rejected")
            {
                throw new TutorModelException(TutorFailure.UsageLimit);
            }
        }

        private static TutorFailure? FindFailure(ResultEvent result) => result switch
        {
            { StopReason: "refusal" } => TutorFailure.Declined,
            { IsError: true } or { StopReason: "max_tokens" } => TutorFailure.Interrupted,
            { Subtype: not "success" } => TutorFailure.Interrupted,
            _ => null,
        };

        private void CheckStart(StartEvent start)
        {
            if (start.ApiKeySource != "none")
            {
                throw new TutorModelException(TutorFailure.AccountNotConnected);
            }

            var isServerConnected = start.McpServers?.Any(
                server => server is { Name: TutorToolSession.ServerName, Status: "connected" }) ?? false;
            if (prompt.Tools.Count > 0 && !isServerConnected)
            {
                throw new TutorModelException(TutorFailure.Interrupted);
            }

            _isLoginChecked = true;
        }

        private IEnumerable<TutorModelEvent> ReadStream(StreamPart part)
        {
            if (!_isLoginChecked)
            {
                throw new TutorModelException(TutorFailure.Interrupted);
            }

            switch (part)
            {
                case { Message.Model: { } model }:
                    _model = model;
                    return [];
                case { ContentBlock: { Type: "tool_use", Name: WebSearchTool, Id: { } id } }:
                    _webSearches.Add(id);
                    return [];
                case { ContentBlock: { Type: "tool_use", Name: var name } }:
                    return ReadLookup(name);
                case { Delta: { Type: "text_delta", Text: { Length: > 0 } text } }:
                    return [ReadText(text)];
                default:
                    return [];
            }
        }

        private IEnumerable<TutorModelEvent> ReadLookup(string? name)
        {
            _needsSeparator = _hasText;
            return prompt.Tools
                .Where(tool => ToolPrefix + tool.Name == name)
                .Select(tool => tool.Source)
                .OfType<TutorSource>()
                .Select(source => new TutorModelSource(source));
        }

        private IEnumerable<TutorModelEvent> ReadPages(JsonElement json)
        {
            if (_webSearches.Count == 0
                || !json.TryGetProperty("message", out var message)
                || !message.TryGetProperty("content", out var content)
                || content.ValueKind != JsonValueKind.Array)
            {
                return [];
            }

            return
            [
                .. content.EnumerateArray()
                    .Where(result => GetText(result, "tool_use_id") is { } id && _webSearches.Contains(id))
                    .Select(result => new TutorModelPages(FindUrls(GetText(result, "content")))),
            ];
        }

        private static string[] FindUrls(string? text) =>
            text is null ? [] : [.. UrlPattern().Matches(text).Select(url => url.Value)];

        [GeneratedRegex("""(?<="url":")https?://[^"\\\s]+""")]
        private static partial Regex UrlPattern();

        private TutorModelText ReadText(string text)
        {
            var separator = _needsSeparator ? "\n\n" : string.Empty;
            _needsSeparator = false;
            _hasText = true;
            return new TutorModelText(separator + text);
        }

        private IEnumerable<TutorModelEvent> ReadResult(ResultEvent result)
        {
            IsFinished = true;
            if (result.Usage is { } usage)
            {
                yield return new TutorModelUsage(
                    _model,
                    usage.InputTokens + usage.CacheCreationInputTokens,
                    usage.CacheReadInputTokens,
                    usage.OutputTokens);
            }

            if (FindFailure(result) is { } failure)
            {
                throw new TutorModelException(failure);
            }
        }
    }

    private sealed record StartEvent(
        [property: JsonPropertyName("apiKeySource")] string? ApiKeySource,
        IReadOnlyList<McpServer>? McpServers);

    private sealed record McpServer(string? Name, string? Status);

    private sealed record LimitEvent(LimitInfo? RateLimitInfo);

    private sealed record LimitInfo(string? Status);

    private sealed record StreamEvent(StreamPart Event);

    private sealed record StreamPart(StreamMessage? Message, StreamBlock? ContentBlock, StreamDelta? Delta);

    private sealed record StreamMessage(string? Model);

    private sealed record StreamBlock(string? Type, string? Name, string? Id);

    private sealed record StreamDelta(string? Type, string? Text);

    private sealed record ResultEvent(string? Subtype, bool IsError, string? StopReason, TokenUsage? Usage);

    private sealed record TokenUsage(
        long InputTokens,
        long CacheCreationInputTokens,
        long CacheReadInputTokens,
        long OutputTokens);
}
