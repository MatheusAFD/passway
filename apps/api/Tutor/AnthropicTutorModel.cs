using System.Runtime.CompilerServices;
using System.Text.Json;
using Anthropic;
using Anthropic.Helpers;
using Anthropic.Models.Beta.Messages;
using Microsoft.Extensions.Options;

namespace Passway.Api.Tutor;

internal sealed class AnthropicTutorModel(HttpClient httpClient, IOptions<TutorOptions> options) : ITutorModel
{
    private const int MaxOutputTokens = 4096;

    private const int MaxCalls = 4;

    private const string FallbackBeta = "server-side-fallback-2026-07-01";

    private static readonly TimeSpan MaxSilence = TimeSpan.FromMinutes(1);

    public async IAsyncEnumerable<TutorModelEvent> ReplyAsync(
        TutorPrompt prompt,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (prompt.CanSearchWeb)
        {
            throw new TutorModelException(TutorFailure.WebSearchUnavailable);
        }

        using var client = new AnthropicClient
        {
            ApiKey = options.Value.AnthropicApiKey,
            HttpClient = httpClient,
            MaxRetries = 0,
            Timeout = MaxSilence,
            StreamIdleTimeout = MaxSilence,
        };
        var messages = CreateMessages(prompt);
        var usage = new TutorModelUsage(options.Value.Model, InputTokens: 0, CachedInputTokens: 0, OutputTokens: 0);
        var hasText = false;
        for (var call = 1; call <= MaxCalls; call++)
        {
            var needsSeparator = hasText;
            var aggregator = new BetaMessageContentAggregator();
            var events = client.Beta.Messages
                .CreateStreaming(
                    CreateRequest(prompt, messages, options.Value.Model, canUseTools: call < MaxCalls),
                    cancellationToken)
                .CollectAsync(aggregator);
            await foreach (var streamEvent in events.WithCancellation(cancellationToken))
            {
                if (streamEvent.TryPickContentBlockDelta(out var block) && block.Delta.TryPickText(out var delta))
                {
                    yield return new TutorModelText(needsSeparator ? $"\n\n{delta.Text}" : delta.Text);
                    needsSeparator = false;
                    hasText = true;
                }
            }

            var message = aggregator.Message();
            usage = Add(usage, message);
            yield return usage;

            if (message.StopReason == BetaStopReason.EndTurn)
            {
                yield break;
            }

            var reply = GetBlocksToSendBack(message);
            var toolCalls = reply.Select(PickToolUse).OfType<BetaToolUseBlock>().ToList();
            if (message.StopReason != BetaStopReason.ToolUse || toolCalls.Count == 0)
            {
                throw new TutorModelException(
                    message.StopReason == BetaStopReason.Refusal ? TutorFailure.Declined : TutorFailure.Interrupted);
            }

            var results = new List<BetaContentBlockParam>();
            foreach (var toolCall in toolCalls)
            {
                var tool = prompt.Tools.SingleOrDefault(tool => tool.Name == toolCall.Name);
                if (tool?.Source is { } source)
                {
                    yield return new TutorModelSource(source);
                }

                results.Add(new BetaToolResultBlockParam
                {
                    ToolUseID = toolCall.ID,
                    IsError = tool is null,
                    Content = tool is null
                        ? "Essa consulta não existe."
                        : await tool.RunAsync(new TutorToolInput(toolCall.Input), cancellationToken),
                });
            }

            messages.Add(new BetaAssistantMessageParam
            {
                Content = reply.Select(block => new BetaContentBlockParam(block.Json)).ToList(),
            });
            messages.Add(new BetaUserMessageParam { Content = results });
        }

        throw new TutorModelException(TutorFailure.Interrupted);
    }

    private static TutorModelUsage Add(TutorModelUsage usage, BetaMessage message) => new(
        message.Model.Raw(),
        usage.InputTokens + message.Usage.InputTokens + (message.Usage.CacheCreationInputTokens ?? 0),
        usage.CachedInputTokens + (message.Usage.CacheReadInputTokens ?? 0),
        usage.OutputTokens + message.Usage.OutputTokens);

    private static BetaToolUseBlock? PickToolUse(BetaContentBlock block) =>
        block.TryPickToolUse(out var toolUse) ? toolUse : null;

    private static List<BetaContentBlock> GetBlocksToSendBack(BetaMessage message)
    {
        var modelSwitch = message.Content.ToList().FindLastIndex(block => block.TryPickFallback(out _));
        return [.. message.Content.Where((block, index) => index >= modelSwitch || block.TryPickText(out _))];
    }

    private static MessageCreateParams CreateRequest(
        TutorPrompt prompt,
        List<BetaMessageParam> messages,
        string model,
        bool canUseTools)
    {
        var request = new MessageCreateParams
        {
            Model = model,
            MaxTokens = prompt.MaxReplyTokens ?? MaxOutputTokens,
            System = prompt.Instructions,
            Messages = messages,
            OutputConfig = new BetaOutputConfig { Effort = Effort.Low },
        };

        if (!model.StartsWith("claude-haiku", StringComparison.Ordinal))
        {
            request = request with { Fallbacks = new Default(), Betas = [FallbackBeta] };
        }

        return prompt.Tools.Count == 0 ? request : WithTools(request, prompt, canUseTools);
    }

    private static MessageCreateParams WithTools(MessageCreateParams request, TutorPrompt prompt, bool canUseTools) =>
        request with
        {
            System = new List<BetaTextBlockParam>
            {
                new() { Text = prompt.Instructions, CacheControl = new BetaCacheControlEphemeral() },
            },
            CacheControl = new BetaCacheControlEphemeral(),
            Tools = [.. prompt.Tools.Select(tool => (BetaToolUnion)CreateTool(tool))],
            ToolChoice = canUseTools ? new BetaToolChoiceAuto() : new BetaToolChoiceNone(),
        };

    private static BetaTool CreateTool(TutorTool tool) => new()
    {
        Name = tool.Name,
        Description = tool.Description,
        InputSchema = new()
        {
            Properties = tool.Parameters.ToDictionary(
                parameter => parameter.Name,
                parameter => JsonSerializer.SerializeToElement(
                    new { type = parameter.Type, description = parameter.Description })),
        },
    };

    private static List<BetaMessageParam> CreateMessages(TutorPrompt prompt)
    {
        var messages = new List<BetaMessageParam>();
        foreach (var (message, reply) in prompt.History)
        {
            AddUserMessage(message);
            messages.Add(new BetaAssistantMessageParam { Content = reply });
        }

        AddUserMessage(prompt.Message);
        return messages;

        void AddUserMessage(string text) => messages.Add(new BetaUserMessageParam
        {
            Content = messages.Count > 0 || prompt.QuestionContext is null
                ? text
                : new List<BetaContentBlockParam>
                {
                    new BetaTextBlockParam { Text = prompt.QuestionContext },
                    new BetaTextBlockParam { Text = text },
                },
        });
    }
}
