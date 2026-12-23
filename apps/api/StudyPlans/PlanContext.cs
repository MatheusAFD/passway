using Passway.Data.Entities;
using Passway.Domain.StudyPlans;
using static Passway.Api.Practice.PracticeQueries;
using static Passway.Api.StudyPlans.PlanTopicQueries;

namespace Passway.Api.StudyPlans;

internal sealed record PlanContext(
    DateTime Now,
    List<PlannedNotice> Notices,
    Dictionary<Guid, TopicTotal> Totals,
    Dictionary<Guid, int> CompletedCounts,
    StudyRoutine Routine)
{
    public DateOnly Today => DateOnly.FromDateTime(Now);

    public StudyRoutine FreeRoutine =>
        Routine.WithoutDays(Notices.Select(notice => notice.ExamDate).OfType<DateOnly>());

    public List<PlanTopic> GetTopics(IEnumerable<StudySession> weekSessions) =>
        ToPlanTopics(Notices, Totals, CompletedCounts, weekSessions, Today);
}
