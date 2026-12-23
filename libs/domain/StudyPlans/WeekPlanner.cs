namespace Passway.Domain.StudyPlans;

public static class WeekPlanner
{
    private const int SessionsToDeserveReview = 3;

    public static IReadOnlyList<PlannedSession> Plan(
        IReadOnlyList<StudySlot> slots,
        IReadOnlyList<PlanTopic> topics,
        IReadOnlyList<ExistingSession> existing,
        DateOnly today)
    {
        var usefulSlots = slots.Where(slot => topics.Any(topic => topic.HasExamAfter(slot.Date))).ToList();
        if (usefulSlots.Count == 0)
        {
            return [];
        }

        List<PlannedSession> standing =
        [
            .. existing
                .Where(session => !IsMissed(session, today))
                .Select(session => new PlannedSession(session.Slot, session.TopicId)),
        ];
        var needsReview = standing.TrueForAll(session => session.TopicId is not null)
            && standing.Count + usefulSlots.Count >= SessionsToDeserveReview;

        var pending = topics.ToDictionary(topic => topic.Id);
        var carriedOver = GetMissedTopics(existing, today);
        List<PlannedSession> planned = [];
        foreach (var slot in needsReview ? usefulSlots.SkipLast(1) : usefulSlots)
        {
            var sameDay = standing.Concat(planned).Where(session => session.Slot.Date == slot.Date).ToList();
            if (ChooseTopic(slot, topics.Select(topic => pending[topic.Id]), sameDay, carriedOver) is not { } topic)
            {
                continue;
            }

            planned.Add(new PlannedSession(slot, topic.Id));
            carriedOver.Remove(topic.Id);
            pending[topic.Id] = topic with { SessionCount = topic.SessionCount + 1 };
        }

        if (needsReview)
        {
            planned.Add(new PlannedSession(usefulSlots[^1], TopicId: null));
        }

        return planned;
    }

    private static PlanTopic? ChooseTopic(
        StudySlot slot,
        IEnumerable<PlanTopic> topics,
        List<PlannedSession> sameDay,
        HashSet<Guid> carriedOver)
    {
        var allTopics = topics.ToList();
        var previousTopicId = sameDay
            .Where(session => session.Slot.Start < slot.Start)
            .MaxBy(session => session.Slot.Start)?.TopicId;
        var previousSubjectId = allTopics.Find(topic => topic.Id == previousTopicId)?.SubjectId;

        return allTopics
            .Where(topic => topic.HasExamAfter(slot.Date))
            .Where(topic => !sameDay.Exists(session => session.TopicId == topic.Id))
            .OrderByDescending(topic => carriedOver.Contains(topic.Id))
            .ThenByDescending(topic => topic.SubjectId != previousSubjectId)
            .ThenByDescending(topic => topic.GetPriority(slot.Date))
            .FirstOrDefault();
    }

    private static HashSet<Guid> GetMissedTopics(IReadOnlyList<ExistingSession> existing, DateOnly today) =>
    [
        .. existing
            .Where(session => session.TopicId is not null)
            .GroupBy(session => session.TopicId!.Value)
            .Where(sessions => IsMissed(
                sessions.OrderBy(session => session.Slot.Date).ThenBy(session => session.Slot.Start).Last(),
                today))
            .Select(sessions => sessions.Key),
    ];

    private static bool IsMissed(ExistingSession session, DateOnly today) =>
        !session.IsCompleted && session.Slot.Date < today;
}
