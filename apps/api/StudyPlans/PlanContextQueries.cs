using Passway.Api.StudyGoals;
using Passway.Data;
using static Passway.Api.Practice.PracticeQueries;

namespace Passway.Api.StudyPlans;

internal static class PlanContextQueries
{
    public static async Task<(PlanContext? Context, StudyPlanError? Error)> LoadPlanContextAsync(
        this AppDbContext db,
        Guid userId,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(now);
        var studied = await db.GetStudiedNoticesAsync(userId, today, cancellationToken);
        if (studied.Count == 0)
        {
            return (null, StudyPlanError.NoExamNotice);
        }

        if (studied[0].HasExamPassed)
        {
            return (null, StudyPlanError.ExamPassed);
        }

        var routine = await db.GetRoutineAsync(userId, today.GetMonday(), cancellationToken);
        if (routine.Availability.Count == 0)
        {
            return (null, StudyPlanError.NoRoutine);
        }

        var context = new PlanContext(
            now,
            await db.GetPlannedNoticesAsync(studied, cancellationToken),
            await GetTopicTotalsAsync(db, studied.GetIds(), userId, cancellationToken),
            await db.CountCompletedSessionsAsync(userId, cancellationToken),
            routine);
        return (context, null);
    }
}
