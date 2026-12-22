using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Passway.Api.Auth;
using Passway.Domain.StudyPlans;

namespace Passway.Api.StudyPlans;

internal static class StudyPlanEndpoints
{
    public static void MapStudyPlan(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/study-plan")
            .WithTags("StudyPlan")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/routine", GetRoutineAsync).WithName("GetStudyRoutine");
        group.MapPut("/routine", SetRoutineAsync)
            .WithName("SetStudyRoutine")
            .ProducesProblem(StatusCodes.Status400BadRequest);
        group.MapPut("/week", EnsureWeekAsync)
            .WithName("EnsureStudyWeek")
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapPut("/sessions/{id:guid}/completion", CompleteAsync)
            .WithName("CompleteStudySession")
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapDelete("/sessions/{id:guid}/completion", UndoCompletionAsync)
            .WithName("UndoStudySessionCompletion")
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<Ok<StudyRoutineResponse>> GetRoutineAsync(
        ClaimsPrincipal user,
        StudyPlanService plans,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(ToResponse(await plans.GetRoutineAsync(user.GetUserId(), cancellationToken)));

    private static async Task<Results<Ok<StudyRoutineResponse>, ProblemHttpResult>> SetRoutineAsync(
        SetStudyRoutineRequest request,
        ClaimsPrincipal user,
        StudyPlanService plans,
        CancellationToken cancellationToken)
    {
        var routine = new StudyRoutine(
            [.. request.Availability.Select(time => new AvailableTime(time.DayOfWeek, time.StartsAt, time.EndsAt))],
            [.. request.Restrictions.Select(restriction => new TimeRestriction(
                restriction.DayOfWeek,
                restriction.Date,
                restriction.StartsAt,
                restriction.EndsAt))]);
        var errors = StudyRoutineValidator.Validate(routine);
        if (errors.Count > 0)
        {
            return TypedResults.Problem(string.Join(' ', errors), statusCode: StatusCodes.Status400BadRequest);
        }

        var userId = user.GetUserId();
        await plans.SetRoutineAsync(userId, routine, cancellationToken);
        return TypedResults.Ok(ToResponse(await plans.GetRoutineAsync(userId, cancellationToken)));
    }

    private static async Task<Results<Ok<StudyWeekResponse>, ProblemHttpResult>> EnsureWeekAsync(
        ClaimsPrincipal user,
        StudyPlanService plans,
        CancellationToken cancellationToken)
    {
        var (week, missing) = await plans.EnsureWeekAsync(user.GetUserId(), cancellationToken);

        return week is null
            ? TypedResults.Problem(missing, statusCode: StatusCodes.Status409Conflict)
            : TypedResults.Ok(week);
    }

    private static Task<Results<NoContent, NotFound>> CompleteAsync(
        Guid id,
        ClaimsPrincipal user,
        StudyPlanService plans,
        CancellationToken cancellationToken) =>
        SetCompletedAsync(id, isCompleted: true, user, plans, cancellationToken);

    private static Task<Results<NoContent, NotFound>> UndoCompletionAsync(
        Guid id,
        ClaimsPrincipal user,
        StudyPlanService plans,
        CancellationToken cancellationToken) =>
        SetCompletedAsync(id, isCompleted: false, user, plans, cancellationToken);

    private static async Task<Results<NoContent, NotFound>> SetCompletedAsync(
        Guid id,
        bool isCompleted,
        ClaimsPrincipal user,
        StudyPlanService plans,
        CancellationToken cancellationToken) =>
        await plans.SetCompletedAsync(user.GetUserId(), id, isCompleted, cancellationToken)
            ? TypedResults.NoContent()
            : TypedResults.NotFound();

    private static StudyRoutineResponse ToResponse(StudyRoutine routine) => new(
        [.. routine.Availability.Select(time => new AvailableTimeResponse(time.DayOfWeek, time.Start, time.End))],
        [.. routine.Restrictions.Select(restriction => new TimeRestrictionResponse(
            restriction.DayOfWeek,
            restriction.Date,
            restriction.Start,
            restriction.End))]);
}
