using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Net.Http.Headers;
using Passway.Api.Tutor;

namespace Passway.Api.AiAccounts;

internal static partial class TutorToolEndpoints
{
    private const string VersionHeader = "MCP-Protocol-Version";

    private const string NewestVersion = "2025-11-25";

    private static readonly string[] SupportedVersions = [NewestVersion, "2025-06-18"];

    public static void MapTutorTools(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/mcp/tutor")
            .AllowAnonymous()
            .ExcludeFromDescription();

        group.MapPost("/", AnswerAsync);
        group.MapMethods("/", [HttpMethods.Get, HttpMethods.Delete], RefuseMethod);
    }

    private static async Task<IResult> AnswerAsync(
        HttpRequest request,
        TutorToolSessions sessions,
        ILogger<TutorToolSessions> logger,
        CancellationToken cancellationToken)
    {
        var (session, refusal) = Authenticate(request, sessions);
        if (session is null)
        {
            return refusal!;
        }

        JsonElement message;
        try
        {
            message = await JsonSerializer.DeserializeAsync<JsonElement>(
                request.Body,
                cancellationToken: cancellationToken);
        }
        catch (JsonException)
        {
            return RefuseMessage(JsonRpcError.Parse);
        }

        if (!IsSupported(request.Headers[VersionHeader]) || !IsJsonRpc(message))
        {
            return RefuseMessage(JsonRpcError.InvalidRequest);
        }

        var hasId = message.TryGetProperty("id", out var id);
        if (hasId && id.ValueKind is not (JsonValueKind.String or JsonValueKind.Number))
        {
            return RefuseMessage(JsonRpcError.InvalidRequest);
        }

        if (GetString(message, "method") is not { } method)
        {
            return message.TryGetProperty("result", out _) || message.TryGetProperty("error", out _)
                ? TypedResults.StatusCode(StatusCodes.Status202Accepted)
                : RefuseMessage(JsonRpcError.InvalidRequest);
        }

        if (!hasId)
        {
            return TypedResults.StatusCode(StatusCodes.Status202Accepted);
        }

        var parameters = GetObject(message, "params");
        return TypedResults.Ok(method switch
        {
            "initialize" => new JsonRpcResponse(id, Initialize(parameters)),
            "ping" => new JsonRpcResponse(id, new { }),
            "tools/list" => new JsonRpcResponse(id, new { tools = session.Tools.Select(DescribeTool) }),
            "tools/call" => await CallAsync(id, parameters, session, logger, cancellationToken),
            _ => new JsonRpcResponse(id, Error: JsonRpcError.MethodNotFound),
        });
    }

    private static ProblemHttpResult RefuseMethod(HttpRequest request, TutorToolSessions sessions)
    {
        var (session, refusal) = Authenticate(request, sessions);
        if (session is null)
        {
            return refusal!;
        }

        request.HttpContext.Response.Headers.Allow = HttpMethods.Post;
        return TypedResults.Problem(statusCode: StatusCodes.Status405MethodNotAllowed);
    }

    private static (TutorToolSession? Session, ProblemHttpResult? Refusal) Authenticate(
        HttpRequest request,
        TutorToolSessions sessions)
    {
        if (request.Headers.ContainsKey(HeaderNames.Origin))
        {
            return (null, TypedResults.Problem(statusCode: StatusCodes.Status403Forbidden));
        }

        var session = AuthenticationHeaderValue.TryParse(request.Headers.Authorization, out var authorization)
            && string.Equals(authorization.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase)
            && authorization.Parameter is { } token
                ? sessions.Find(token)
                : null;
        return session is null
            ? (null, TypedResults.Problem(statusCode: StatusCodes.Status401Unauthorized))
            : (session, null);
    }

    private static bool IsSupported(string? version) => version is null || SupportedVersions.Contains(version);

    private static bool IsJsonRpc(JsonElement message) =>
        message.ValueKind == JsonValueKind.Object && GetString(message, "jsonrpc") == "2.0";

    private static BadRequest<JsonRpcResponse> RefuseMessage(JsonRpcError error) =>
        TypedResults.BadRequest(new JsonRpcResponse(Id: null, Error: error));

    private static object Initialize(JsonElement? parameters)
    {
        var asked = parameters is { } values ? GetString(values, "protocolVersion") : null;
        return new
        {
            protocolVersion = SupportedVersions.Contains(asked) ? asked : NewestVersion,
            capabilities = new { tools = new { } },
            serverInfo = new { name = TutorToolSession.ServerName, version = "1.0.0" },
        };
    }

    private static object DescribeTool(TutorTool tool) => new
    {
        name = tool.Name,
        description = tool.Description,
        inputSchema = new
        {
            type = "object",
            properties = tool.Parameters.ToDictionary(
                parameter => parameter.Name,
                parameter => new { type = parameter.Type, description = parameter.Description }),
            additionalProperties = false,
        },
        annotations = new { readOnlyHint = true },
    };

    private static async Task<JsonRpcResponse> CallAsync(
        JsonElement id,
        JsonElement? parameters,
        TutorToolSession session,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        if (parameters is not { } values
            || GetString(values, "name") is not { } name
            || !TryGetInput(values, out var input))
        {
            return new JsonRpcResponse(id, Error: JsonRpcError.InvalidParams);
        }

        var answer = await RunAsync(session, name, input, logger, cancellationToken);
        return new JsonRpcResponse(id, new
        {
            content = new[] { new { type = "text", text = answer.Text } },
            isError = answer.IsError,
        });
    }

    private static async Task<TutorToolAnswer> RunAsync(
        TutorToolSession session,
        string name,
        TutorToolInput input,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        try
        {
            return await session.RunAsync(name, input, cancellationToken);
        }
        catch (Exception exception)
        {
            LogFailure(logger, exception.GetType().Name);
            return TutorToolAnswer.Refuse("A consulta falhou. Responda com o que já tem.");
        }
    }

    private static bool TryGetInput(JsonElement parameters, out TutorToolInput input)
    {
        input = TutorToolInput.Empty;
        if (!parameters.TryGetProperty("arguments", out var arguments) || arguments.ValueKind == JsonValueKind.Null)
        {
            return true;
        }

        if (arguments.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        input = new TutorToolInput(arguments.Deserialize<Dictionary<string, JsonElement>>()!);
        return true;
    }

    private static JsonElement? GetObject(JsonElement parent, string name) =>
        parent.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Object ? value : null;

    private static string? GetString(JsonElement parent, string name) =>
        parent.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    [LoggerMessage(LogLevel.Warning, "A study lookup failed: {Failure}.")]
    private static partial void LogFailure(ILogger logger, string failure);
}
