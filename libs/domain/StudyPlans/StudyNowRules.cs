namespace Passway.Domain.StudyPlans;

public static class StudyNowRules
{
    public static NextSession? FindSession(IReadOnlyList<DaySession> sessions, DateTime now)
    {
        var open = sessions.Where(session => !session.IsCompleted).ToList();
        var started = open.Where(session => session.StartedAt?.Date == now.Date).MaxBy(session => session.StartedAt);
        if (started is not null)
        {
            return new NextSession(started.Id, StudyNowCase.ContinueSession, StudyNowReason.SessionStarted);
        }

        var time = TimeOnly.FromDateTime(now);
        var planned = open
            .Where(session => !session.IsExtra && session.Slot.Date == DateOnly.FromDateTime(now))
            .OrderBy(session => session.Slot.Start)
            .ToList();
        if (planned.Find(session => session.Slot.End > time) is { } next)
        {
            var reason = next.Slot.Start <= time ? StudyNowReason.PlannedNow : StudyNowReason.PlannedLater;
            return new NextSession(next.Id, StudyNowCase.PlannedSession, reason);
        }

        return planned.Count > 0
            ? new NextSession(planned[0].Id, StudyNowCase.EarlierSession, StudyNowReason.PlannedEarlier)
            : null;
    }

    public static bool IsDoneForToday(IReadOnlyList<DaySession> sessions, DateOnly today) =>
        sessions.Any(session => session.IsCompleted && session.Slot.Date == today);
}
