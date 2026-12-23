using System.Text.Json;
using System.Text.Json.Serialization;

namespace Passway.Api.AiAccounts;

internal sealed record JsonRpcResponse(
    JsonElement? Id,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] object? Result = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] JsonRpcError? Error = null)
{
    [JsonPropertyName("jsonrpc")]
    [JsonPropertyOrder(-1)]
    public string Version { get; } = "2.0";
}

internal sealed record JsonRpcError(int Code, string Message)
{
    public static readonly JsonRpcError Parse = new(-32700, "Parse error");

    public static readonly JsonRpcError InvalidRequest = new(-32600, "Invalid request");

    public static readonly JsonRpcError MethodNotFound = new(-32601, "Method not found");

    public static readonly JsonRpcError InvalidParams = new(-32602, "Invalid params");
}
