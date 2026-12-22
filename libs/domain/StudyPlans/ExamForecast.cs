namespace Passway.Domain.StudyPlans;

public static class ExamForecast
{
    private const int DaysPerWeek = 7;

    /// <summary>Plans week after week until the exam and returns the topics that get at least one session.</summary>
    public static IReadOnlySet<Guid> GetCoveredTopics(
        StudyRoutine routine,
        IReadOnlyList<PlanTopic> topics,
        IReadOnlySet<Guid> alreadyCovered,
        DateOnly from,
        DateOnly examDate)
    {
        var pending = topics.ToDictionary(topic => topic.Id);
        var covered = pending.Keys.Where(alreadyCovered.Contains).ToHashSet();
        for (var week = from; week < examDate && covered.Count < pending.Count; week = week.AddDays(DaysPerWeek))
        {
            var nextWeek = week.AddDays(DaysPerWeek);
            var slots = StudyCalendar.GetSessionSlots(
                routine,
                week.ToDateTime(TimeOnly.MinValue),
                nextWeek < examDate ? nextWeek : examDate,
                []);
            foreach (var session in WeekPlanner.Plan(slots, [.. topics.Select(topic => pending[topic.Id])], [], week))
            {
                if (session.TopicId is { } topicId)
                {
                    covered.Add(topicId);
                    pending[topicId] = pending[topicId] with { SessionCount = pending[topicId].SessionCount + 1 };
                }
            }
        }

        return covered;
    }
}
