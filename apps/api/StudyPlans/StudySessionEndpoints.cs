using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Passway.Api.Auth;

namespace Passway.Api.StudyPlans;

internal static class StudySessionEndpoints
{
    public static void MapStudySessions(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/study-plan")
            .WithTags("StudyPlan")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/now", GetNowAsync).WithName("GetStudyNow");
        group.MapPost("/sessions", CreateAsync)
            .WithName("CreateStudySession")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesStudyPlanProblem();
        group.MapGet("/sessions/{id:guid}", GetAsync)
            .WithName("GetStudySession")
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPut("/sessions/{id:guid}/start", StartAsync)
            .WithName("StartStudySession")
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPut("/sessions/{id:guid}/completion", CompleteAsync)
            .WithName("CompleteStudySession")
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapDelete("/sessions/{id:guid}/completion", UndoCompletionAsync)
            .WithName("UndoStudySessionCompletion")
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<Ok<StudyNowResponse>> GetNowAsync(
        ClaimsPrincipal user,
        StudyNowService studyNow,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await studyNow.GetAsync(user.GetUserId(), cancellationToken));

    private static async Task<Results<Created<StudySessionDetailsResponse>, NotFound, ProblemHttpResult>> CreateAsync(
        CreateStudySessionRequest request,
        ClaimsPrincipal user,
        StudySessionService sessions,
        CancellationToken cancellationToken)
    {
        var (session, error) = await sessions.CreateAsync(
            user.GetUserId(),
            request.Minutes,
            request.TopicSlug,
            cancellationToken);
        if (error is { } reason)
        {
            return StudyPlanProblems.Describe(reason);
        }

        return session is null
            ? TypedResults.NotFound()
            : TypedResults.Created($"/api/study-plan/sessions/{session.Id}", session);
    }

    private static async Task<Results<Ok<StudySessionDetailsResponse>, NotFound>> GetAsync(
        Guid id,
        ClaimsPrincipal user,
        StudySessionService sessions,
        CancellationToken cancellationToken) =>
        await sessions.GetAsync(user.GetUserId(), id, cancellationToken) is { } session
            ? TypedResults.Ok(session)
            : TypedResults.NotFound();

    private static async Task<Results<Ok<StudySessionDetailsResponse>, NotFound>> StartAsync(
        Guid id,
        ClaimsPrincipal user,
        StudySessionService sessions,
        CancellationToken cancellationToken) =>
        await sessions.StartAsync(user.GetUserId(), id, cancellationToken) is { } session
            ? TypedResults.Ok(session)
            : TypedResults.NotFound();

    private static Task<Results<NoContent, NotFound>> CompleteAsync(
        Guid id,
        ClaimsPrincipal user,
        StudySessionService sessions,
        CancellationToken cancellationToken) =>
        SetCompletedAsync(id, isCompleted: true, user, sessions, cancellationToken);

    private static Task<Results<NoContent, NotFound>> UndoCompletionAsync(
        Guid id,
        ClaimsPrincipal user,
        StudySessionService sessions,
        CancellationToken cancellationToken) =>
        SetCompletedAsync(id, isCompleted: false, user, sessions, cancellationToken);

    private static async Task<Results<NoContent, NotFound>> SetCompletedAsync(
        Guid id,
        bool isCompleted,
        ClaimsPrincipal user,
        StudySessionService sessions,
        CancellationToken cancellationToken) =>
        await sessions.SetCompletedAsync(user.GetUserId(), id, isCompleted, cancellationToken)
            ? TypedResults.NoContent()
            : TypedResults.NotFound();
}
