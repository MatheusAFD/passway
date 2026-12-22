using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;
using Passway.Api.Auth;

namespace Passway.Api.Tutor;

internal static class TutorEndpoints
{
    public static void MapTutor(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/practice/questions/{id:guid}/tutor-turns")
            .WithTags("Tutor")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/", GetTurnsAsync)
            .WithName("GetTutorTurns");
        group.MapPost("/", AskAsync)
            .WithName("AskTutor")
            .Produces<TutorEvent>(StatusCodes.Status200OK, "text/event-stream")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
    }

    private static async Task<Ok<IReadOnlyList<TutorTurnResponse>>> GetTurnsAsync(
        Guid id,
        ClaimsPrincipal user,
        TutorService tutor,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await tutor.GetTurnsAsync(user.GetUserId(), id, cancellationToken));

    private static async Task<Results<ServerSentEventsResult<TutorEvent>, NotFound, ProblemHttpResult>> AskAsync(
        Guid id,
        AskTutorRequest request,
        ClaimsPrincipal user,
        TutorService tutor,
        IOptions<TutorOptions> options,
        CancellationToken cancellationToken)
    {
        var (reply, error) = await tutor.AskAsync(user.GetUserId(), id, request.Message, cancellationToken);

        return error switch
        {
            null => TypedResults.ServerSentEvents(reply!),
            TutorError.QuestionNotFound => TypedResults.NotFound(),
            _ => TutorProblems.Describe(error.Value, options.Value),
        };
    }
}
