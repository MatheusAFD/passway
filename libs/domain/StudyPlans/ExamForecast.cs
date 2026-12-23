namespace Passway.Domain.StudyPlans;

public static class ExamForecast
{
    private const int DaysPerWeek = 7;

    public static IReadOnlyDictionary<Guid, DateOnly> GetStudyDates(
        StudyRoutine routine,
        IReadOnlyList<PlanTopic> topics,
        IReadOnlyDictionary<Guid, DateOnly> alreadyPlanned,
        DateOnly from)
    {
        var studyDates = alreadyPlanned.ToDictionary();
        var pending = topics.ToDictionary(topic => topic.Id);
        for (var week = from; IsAnyTopicWaiting(topics, studyDates, week); week = week.AddDays(DaysPerWeek))
        {
            var slots = StudyCalendar.GetSessionSlots(
                routine,
                week.ToDateTime(TimeOnly.MinValue),
                week.AddDays(DaysPerWeek),
                []);
            foreach (var session in WeekPlanner.Plan(slots, [.. topics.Select(topic => pending[topic.Id])], [], week))
            {
                if (session.TopicId is { } topicId)
                {
                    studyDates.TryAdd(topicId, session.Slot.Date);
                    pending[topicId] = pending[topicId] with { SessionCount = pending[topicId].SessionCount + 1 };
                }
            }
        }

        return studyDates;
    }

    private static bool IsAnyTopicWaiting(
        IReadOnlyList<PlanTopic> topics,
        Dictionary<Guid, DateOnly> studyDates,
        DateOnly week) =>
        topics.Any(topic => !studyDates.ContainsKey(topic.Id) && topic.HasDatedExamAfter(week));
}
