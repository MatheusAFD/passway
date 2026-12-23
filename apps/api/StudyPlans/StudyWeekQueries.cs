using Microsoft.EntityFrameworkCore;
using Passway.Data;
using Passway.Data.Entities;

namespace Passway.Api.StudyPlans;

internal static class StudyWeekQueries
{
    public static IQueryable<StudyWeek> GetWeeksToPlan(this AppDbContext db, Guid userId, DateOnly startsOn) =>
        db.StudyWeeks
            .AsSplitQuery()
            .Include(week => week.ExamNotices)
            .Include(week => week.Sessions)
            .Where(week => week.UserId == userId && week.StartsOn == startsOn);

    public static Task<StudyWeek> GetOrAddWeekAsync(
        this AppDbContext db,
        Guid userId,
        PlanContext context,
        CancellationToken cancellationToken) =>
        db.GetOrAddWeekAsync(
            userId,
            context.Today.GetMonday(),
            context.Notices[0].Id,
            context.Notices[0].ExamDate,
            cancellationToken);

    public static async Task<StudyWeek> GetOrAddWeekAsync(
        this AppDbContext db,
        Guid userId,
        DateOnly startsOn,
        Guid primaryNoticeId,
        DateOnly? primaryExamDate,
        CancellationToken cancellationToken)
    {
        var week = await db.GetWeeksToPlan(userId, startsOn).SingleOrDefaultAsync(cancellationToken);
        if (week is null)
        {
            week = new StudyWeek
            {
                UserId = userId,
                StartsOn = startsOn,
                ExamNoticeId = primaryNoticeId,
                ExamDate = primaryExamDate,
            };
            db.StudyWeeks.Add(week);
        }

        return week;
    }

    public static Task ForgetPlanAsync(
        this AppDbContext db,
        Guid userId,
        DateOnly startsOn,
        CancellationToken cancellationToken) =>
        db.StudyWeeks
            .Where(week => week.UserId == userId && week.StartsOn == startsOn)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(week => week.PlannedAt, (DateTimeOffset?)null),
                cancellationToken);

    public static async Task PlanAgainAsync(
        this AppDbContext db,
        StudyWeek week,
        PlanContext context,
        DateTimeOffset plannedAt,
        CancellationToken cancellationToken)
    {
        var plan = WeekPlan.Create(week, context);
        foreach (var session in plan.Removed)
        {
            week.Sessions.Remove(session);
        }

        db.RemoveRange(plan.Removed);
        db.AddRange(plan.Added);
        SetNotices(week, context);
        week.PlannedAt = plannedAt;
        await db.SaveChangesAsync(cancellationToken);
    }

    public static bool HasExamPassed(this StudyWeekExamNotice planned, DateOnly today) => planned.ExamDate < today;

    private static void SetNotices(StudyWeek week, PlanContext context)
    {
        var notices = context.Notices;
        week.ExamNoticeId = notices[0].Id;
        week.ExamDate = notices[0].ExamDate;
        var replaced = week.ExamNotices
            .Where(planned => !planned.HasExamPassed(context.Today)
                || notices.Exists(notice => notice.Id == planned.ExamNoticeId))
            .ToList();
        foreach (var planned in replaced)
        {
            week.ExamNotices.Remove(planned);
        }

        foreach (var notice in notices)
        {
            week.ExamNotices.Add(new StudyWeekExamNotice
            {
                ExamNoticeId = notice.Id,
                ExamDate = notice.ExamDate,
                Priority = notice.Priority,
            });
        }
    }
}
