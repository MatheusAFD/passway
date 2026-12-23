using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Passway.Api.Auth;

namespace Passway.Api.StudyGoals;

internal static class StudyGoalEndpoints
{
    public static void MapStudyGoals(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/study-goals")
            .WithTags("StudyGoals")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/", ListAsync).WithName("ListStudyGoals");
        group.MapGet("/progress", GetProgressAsync).WithName("GetStudyGoalsProgress");
        group.MapGet("/{slug}/impact", GetImpactAsync)
            .WithName("GetStudyGoalImpact")
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPut("/{slug}", SaveAsync)
            .WithName("SaveStudyGoal")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapDelete("/{slug}", RemoveAsync)
            .WithName("RemoveStudyGoal")
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<Ok<IReadOnlyList<StudyGoalResponse>>> ListAsync(
        ClaimsPrincipal user,
        StudyGoalService goals,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await goals.ListAsync(user.GetUserId(), cancellationToken));

    private static async Task<Ok<IReadOnlyList<StudyGoalProgressResponse>>> GetProgressAsync(
        ClaimsPrincipal user,
        StudyGoalProgressService progress,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await progress.GetProgressAsync(user.GetUserId(), cancellationToken));

    private static async Task<Results<Ok<StudyGoalImpactResponse>, NotFound>> GetImpactAsync(
        string slug,
        ClaimsPrincipal user,
        StudyGoalProgressService progress,
        CancellationToken cancellationToken) =>
        await progress.GetImpactAsync(user.GetUserId(), slug, cancellationToken) is { } impact
            ? TypedResults.Ok(impact)
            : TypedResults.NotFound();

    private static async Task<Results<Ok<StudyGoalResponse>, NotFound, ProblemHttpResult>> SaveAsync(
        string slug,
        SaveStudyGoalRequest request,
        ClaimsPrincipal user,
        StudyGoalService goals,
        CancellationToken cancellationToken)
    {
        var (goal, error) = await goals.SaveAsync(
            user.GetUserId(),
            slug,
            request.ExamDate,
            request.Priority,
            cancellationToken);

        return error switch
        {
            null => TypedResults.Ok(goal),
            StudyGoalError.NotFound => TypedResults.NotFound(),
            { } other => StudyGoalProblems.Describe(other),
        };
    }

    private static async Task<Results<NoContent, NotFound>> RemoveAsync(
        string slug,
        ClaimsPrincipal user,
        StudyGoalService goals,
        CancellationToken cancellationToken) =>
        await goals.RemoveAsync(user.GetUserId(), slug, cancellationToken)
            ? TypedResults.NoContent()
            : TypedResults.NotFound();
}
