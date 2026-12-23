using Passway.Data.Entities;
using Passway.Domain.StudyPlans;
using static Passway.Api.StudyPlans.StudyWeekDays;

namespace Passway.Api.StudyPlans;

internal sealed record WeekPlan(List<StudySession> Kept, List<StudySession> Removed, List<StudySession> Added)
{
    public static bool IsOutdated(StudyWeek week, PlanContext context) =>
        week.PlannedAt is not { } plannedAt
        || !WasPlannedWith(week, context)
        || week.Sessions.Any(session => session.IsMissed(context.Today)
            && session.Date >= DateOnly.FromDateTime(plannedAt.ToSaoPaulo()));

    public static WeekPlan Create(StudyWeek week, PlanContext context)
    {
        var removed = week.Sessions.Where(session => session.CanBeReplaced(context.Now)).ToList();
        var kept = week.Sessions.Except(removed).ToList();

        return new WeekPlan(kept, removed, PlanSessions(week, kept, context));
    }

    private static bool WasPlannedWith(StudyWeek week, PlanContext context) =>
        week.ExamNotices
            .Where(planned => !planned.HasExamPassed(context.Today))
            .Select(planned => (planned.ExamNoticeId, planned.ExamDate, planned.Priority))
            .ToHashSet()
            .SetEquals(context.Notices.Select(notice => (notice.Id, notice.ExamDate, notice.Priority)));

    private static List<StudySession> PlanSessions(StudyWeek week, List<StudySession> kept, PlanContext context)
    {
        List<ExistingSession> existing =
        [
            .. kept
                .Where(session => !session.IsExtra || session.CompletedAt is not null)
                .Select(session => new ExistingSession(
                    new StudySlot(session.Date, session.StartsAt, session.EndsAt),
                    session.TopicId,
                    session.CompletedAt is not null)),
        ];
        var slots = StudyCalendar.GetSessionSlots(
            context.FreeRoutine,
            context.Now,
            week.StartsOn.AddDays(DaysPerWeek),
            [.. existing.Select(session => session.Slot)]);

        return
        [
            .. WeekPlanner.Plan(slots, context.GetTopics(kept), existing, context.Today)
                .Select(planned => new StudySession
                {
                    StudyWeekId = week.Id,
                    Date = planned.Slot.Date,
                    StartsAt = planned.Slot.Start,
                    EndsAt = planned.Slot.End,
                    Kind = planned.TopicId is null ? StudySessionKind.Review : StudySessionKind.Study,
                    TopicId = planned.TopicId,
                }),
        ];
    }
}
