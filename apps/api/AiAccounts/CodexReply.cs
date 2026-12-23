using System.Text.Json;
using Passway.Api.Tutor;

namespace Passway.Api.AiAccounts;

internal sealed class CodexReply(TutorPrompt prompt, string model)
{
    private string _model = model;

    private string? _messageId;

    public bool IsFinished { get; private set; }

    public TutorModelEvent? Receive(CodexMessage notification)
    {
        var content = notification.Params;
        switch (notification.Method)
        {
            case "item/started":
                return FindSource(CodexAppServer.Read<CodexItemChanged>(content).Item);
            case "item/completed" when prompt.CanSearchWeb:
                return FindPages(CodexAppServer.Read<CodexItemChanged>(content).Item);
            case "item/agentMessage/delta":
                return CreateText(CodexAppServer.Read<CodexTextDelta>(content));
            case "model/rerouted":
                _model = CodexAppServer.Read<CodexModelRerouted>(content).ToModel;
                return null;
            case "thread/tokenUsage/updated":
                return CreateUsage(CodexAppServer.Read<CodexUsageUpdated>(content).TokenUsage.Total);
            case "turn/completed":
                Finish(CodexAppServer.Read<CodexTurnCompleted>(content).Turn);
                return null;
            default:
                return null;
        }
    }

    private TutorModelSource? FindSource(CodexItem item)
    {
        switch (item)
        {
            case { Type: "userMessage" or "reasoning" or "agentMessage" }:
                return null;
            case { Type: "webSearch" } when prompt.CanSearchWeb:
                return null;
            case { Type: "mcpToolCall", Server: TutorToolSession.ServerName }:
                var tool = prompt.Tools.SingleOrDefault(tool => tool.Name == item.Tool);
                return tool?.Source is { } source ? new TutorModelSource(source) : null;
            default:
                throw new TutorModelException(TutorFailure.Interrupted);
        }
    }

    private static TutorModelPages? FindPages(CodexItem item) => item is { Type: "webSearch", Results: { } results }
        ? new TutorModelPages([.. results.Select(page => page.Url).OfType<string>()])
        : null;

    private TutorModelText CreateText(CodexTextDelta delta)
    {
        var needsSeparator = _messageId is not null && _messageId != delta.ItemId;
        _messageId = delta.ItemId;
        return new TutorModelText(needsSeparator ? $"\n\n{delta.Delta}" : delta.Delta);
    }

    private TutorModelUsage CreateUsage(CodexTokens tokens) => new(
        _model,
        tokens.InputTokens - tokens.CachedInputTokens,
        tokens.CachedInputTokens,
        tokens.OutputTokens);

    private void Finish(CodexTurn turn)
    {
        if (turn.Status != "completed")
        {
            throw new TutorModelException(FindFailure(turn.Error));
        }

        IsFinished = true;
    }

    private static TutorFailure FindFailure(CodexTurnError? error)
    {
        if (error is not { CodexErrorInfo: { ValueKind: JsonValueKind.String } reason })
        {
            return TutorFailure.Interrupted;
        }

        return reason.GetString() switch
        {
            "usageLimitExceeded" => TutorFailure.UsageLimit,
            "unauthorized" => TutorFailure.AccountNotConnected,
            _ => TutorFailure.Interrupted,
        };
    }
}
