using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Passway.Api.Auth;

namespace Passway.Api.StudyPlans;

internal static class DayOffEndpoints
{
    public static void MapDaysOff(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/study-plan/days-off/{date}")
            .WithTags("StudyPlan")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/preview", PreviewAsync)
            .WithName("PreviewDayOff")
            .ProducesStudyPlanProblem();
        group.MapPut("/", TakeAsync).WithName("TakeDayOff");
        group.MapDelete("/", CancelAsync).WithName("CancelDayOff");
    }

    private static async Task<Results<Ok<DayOffPreviewResponse>, ProblemHttpResult>> PreviewAsync(
        DateOnly date,
        ClaimsPrincipal user,
        DayOffService daysOff,
        CancellationToken cancellationToken)
    {
        if (daysOff.FindPreviewError(date) is { } dateError)
        {
            return DayOffProblems.Describe(dateError);
        }

        var (preview, error) = await daysOff.PreviewAsync(user.GetUserId(), date, cancellationToken);

        return error is { } reason ? StudyPlanProblems.Describe(reason) : TypedResults.Ok(preview);
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> TakeAsync(
        DateOnly date,
        ClaimsPrincipal user,
        DayOffService daysOff,
        CancellationToken cancellationToken) =>
        await daysOff.TakeAsync(user.GetUserId(), date, cancellationToken) is { } error
            ? DayOffProblems.Describe(error)
            : TypedResults.NoContent();

    private static async Task<NoContent> CancelAsync(
        DateOnly date,
        ClaimsPrincipal user,
        DayOffService daysOff,
        CancellationToken cancellationToken)
    {
        await daysOff.CancelAsync(user.GetUserId(), date, cancellationToken);
        return TypedResults.NoContent();
    }
}
