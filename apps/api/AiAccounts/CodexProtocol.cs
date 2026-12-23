using System.Text.Json;
using System.Text.Json.Serialization;

namespace Passway.Api.AiAccounts;

internal sealed record CodexMessage(
    JsonElement? Id,
    string? Method,
    JsonElement Params,
    JsonElement Result,
    JsonElement? Error)
{
    public bool IsRequest => Id is not null && Method is not null;

    public bool Answers(int id) =>
        Method is null && Id is { ValueKind: JsonValueKind.Number } answered && answered.GetInt32() == id;
}

internal sealed record CodexAccountResult(CodexAccount? Account);

internal sealed record CodexAccount(string Type);

internal sealed record CodexConfigResult(CodexConfig Config);

internal sealed record CodexConfig(
    [property: JsonPropertyName("mcp_servers")] IReadOnlyDictionary<string, CodexServer>? Servers);

internal sealed record CodexServer;

internal sealed record CodexThreadResult(CodexThread Thread, string Model);

internal sealed record CodexThread(string Id);

internal sealed record CodexItemChanged(CodexItem Item);

internal sealed record CodexItem(string Type, string? Server, string? Tool, IReadOnlyList<CodexPage>? Results);

internal sealed record CodexPage(string? Url);

internal sealed record CodexTextDelta(string ItemId, string Delta);

internal sealed record CodexModelRerouted(string ToModel);

internal sealed record CodexUsageUpdated(CodexUsage TokenUsage);

internal sealed record CodexUsage(CodexTokens Total);

internal sealed record CodexTokens(long InputTokens, long CachedInputTokens, long OutputTokens);

internal sealed record CodexTurnCompleted(CodexTurn Turn);

internal sealed record CodexTurn(string Status, CodexTurnError? Error);

internal sealed record CodexTurnError(JsonElement CodexErrorInfo);
