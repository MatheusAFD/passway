using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Passway.Api.Auth;

namespace Passway.Api.StudyGoals;

internal static class PrimaryStudyGoalEndpoints
{
    public static void MapPrimaryStudyGoal(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/study-goal")
            .WithTags("StudyGoal")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/", GetAsync).WithName("GetStudyGoal");
        group.MapPut("/", SetAsync)
            .WithName("SetStudyGoal")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<Results<Ok<StudyGoalResponse>, NoContent>> GetAsync(
        ClaimsPrincipal user,
        StudyGoalService goals,
        CancellationToken cancellationToken)
    {
        var studied = await goals.ListAsync(user.GetUserId(), cancellationToken);

        return studied.Count == 0 ? TypedResults.NoContent() : TypedResults.Ok(studied[0]);
    }

    private static async Task<Results<Ok<StudyGoalResponse>, NotFound, ProblemHttpResult>> SetAsync(
        SetStudyGoalRequest request,
        ClaimsPrincipal user,
        StudyGoalService goals,
        CancellationToken cancellationToken)
    {
        var (goal, error) = await goals.SaveOrReplaceAllAsync(
            user.GetUserId(),
            request.ExamNoticeSlug,
            request.ExamDate,
            cancellationToken);

        return error switch
        {
            null => TypedResults.Ok(goal),
            StudyGoalError.NotFound => TypedResults.NotFound(),
            { } other => StudyGoalProblems.Describe(other),
        };
    }
}
