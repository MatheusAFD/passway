using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;
using Passway.Api.Auth;
using Passway.Api.Tutor;

namespace Passway.Api.Assistant;

internal static class AssistantEndpoints
{
    public static void MapAssistant(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/assistant/turns")
            .WithTags("Assistant")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/", GetTurnsAsync)
            .WithName("GetAssistantTurns");
        group.MapPost("/", AskAsync)
            .WithName("AskAssistant")
            .Produces<TutorEvent>(StatusCodes.Status200OK, "text/event-stream")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        group.MapDelete("/", ClearAsync)
            .WithName("ClearAssistantTurns");
    }

    private static async Task<Ok<IReadOnlyList<TutorTurnResponse>>> GetTurnsAsync(
        ClaimsPrincipal user,
        AssistantService assistant,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await assistant.GetTurnsAsync(user.GetUserId(), cancellationToken));

    private static async Task<Results<ServerSentEventsResult<TutorEvent>, ProblemHttpResult>> AskAsync(
        AskTutorRequest request,
        ClaimsPrincipal user,
        AssistantService assistant,
        IOptions<TutorOptions> options,
        CancellationToken cancellationToken)
    {
        var (reply, error) = await assistant.AskAsync(user.GetUserId(), request.Message, cancellationToken);

        return error is { } reason
            ? TutorProblems.Describe(reason, options.Value)
            : TypedResults.ServerSentEvents(reply!);
    }

    private static async Task<NoContent> ClearAsync(
        ClaimsPrincipal user,
        AssistantService assistant,
        CancellationToken cancellationToken)
    {
        await assistant.ClearAsync(user.GetUserId(), cancellationToken);
        return TypedResults.NoContent();
    }
}
