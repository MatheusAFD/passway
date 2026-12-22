using System.Runtime.CompilerServices;
using Anthropic;
using Anthropic.Helpers;
using Anthropic.Models.Beta.Messages;
using Microsoft.Extensions.Options;

namespace Passway.Api.Tutor;

internal sealed class AnthropicTutorModel(HttpClient httpClient, IOptions<TutorOptions> options) : ITutorModel
{
    private const int MaxOutputTokens = 4096;

    private const string FallbackBeta = "server-side-fallback-2026-07-01";

    private static readonly TimeSpan MaxSilence = TimeSpan.FromMinutes(1);

    public async IAsyncEnumerable<TutorModelEvent> ReplyAsync(
        TutorPrompt prompt,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        // A retry after a lost connection could be billed twice, so the person decides whether to ask again.
        using var client = new AnthropicClient
        {
            ApiKey = options.Value.AnthropicApiKey,
            HttpClient = httpClient,
            MaxRetries = 0,
            Timeout = MaxSilence,
            StreamIdleTimeout = MaxSilence,
        };
        var aggregator = new BetaMessageContentAggregator();
        var events = client.Beta.Messages
            .CreateStreaming(CreateRequest(prompt, options.Value.Model), cancellationToken)
            .CollectAsync(aggregator);
        await foreach (var streamEvent in events.WithCancellation(cancellationToken))
        {
            if (streamEvent.TryPickContentBlockDelta(out var block) && block.Delta.TryPickText(out var delta))
            {
                yield return new TutorModelText(delta.Text);
            }
        }

        var message = aggregator.Message();
        yield return new TutorModelUsage(message.Model.Raw(), message.Usage.InputTokens, message.Usage.OutputTokens);

        if (message.StopReason != BetaStopReason.EndTurn)
        {
            throw new TutorModelException(
                message.StopReason == BetaStopReason.Refusal ? TutorFailure.Declined : TutorFailure.Interrupted);
        }
    }

    private static MessageCreateParams CreateRequest(TutorPrompt prompt, string model)
    {
        var request = new MessageCreateParams
        {
            Model = model,
            MaxTokens = MaxOutputTokens,
            System = prompt.Instructions,
            Messages = CreateMessages(prompt),
            OutputConfig = new BetaOutputConfig { Effort = Effort.Low },
        };

        return model.StartsWith("claude-haiku", StringComparison.Ordinal)
            ? request
            : request with { Fallbacks = new Default(), Betas = [FallbackBeta] };
    }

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
            Content = messages.Count > 0
                ? text
                : new List<BetaContentBlockParam>
                {
                    new BetaTextBlockParam { Text = prompt.QuestionContext },
                    new BetaTextBlockParam { Text = text },
                },
        });
    }
}
