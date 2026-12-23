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
            .ProducesValidationProblem();
        group.MapPut("/week", EnsureWeekAsync)
            .WithName("EnsureStudyWeek")
            .ProducesStudyPlanProblem();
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
        var (week, error) = await plans.EnsureWeekAsync(user.GetUserId(), cancellationToken);

        return error is { } reason ? StudyPlanProblems.Describe(reason) : TypedResults.Ok(week);
    }

    private static StudyRoutineResponse ToResponse(StudyRoutine routine) => new(
        [.. routine.Availability.Select(time => new AvailableTimeResponse(time.DayOfWeek, time.Start, time.End))],
        [.. routine.Restrictions.Select(restriction => new TimeRestrictionResponse(
            restriction.DayOfWeek,
            restriction.Date,
            restriction.Start,
            restriction.End))]);
}
