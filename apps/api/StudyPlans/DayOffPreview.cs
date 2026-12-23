using Passway.Data.Entities;

namespace Passway.Api.StudyPlans;

internal static class DayOffPreview
{
    public static DayOffPreviewResponse Create(
        DateOnly date,
        List<StudySession> now,
        List<StudySession> after,
        Dictionary<Guid, Topic> topics,
        DateOnly today) => new(
        date,
        Describe(now, topics, today),
        Describe(after, topics, today),
        [
            .. GetStudiedTopicIds(now, today)
                .Except(GetStudiedTopicIds(after, today))
                .Select(topicId => topics[topicId])
                .Select(topic => new DayOffTopicResponse(topic.Slug, topic.Name, topic.Subject.Name)),
        ]);

    private static IEnumerable<Guid> GetStudiedTopicIds(List<StudySession> sessions, DateOnly today) =>
        sessions
            .Where(session => session.CompletedAt is not null || session.IsPending(today))
            .OrderBy(session => session.Date)
            .ThenBy(session => session.StartsAt)
            .Select(session => session.TopicId)
            .OfType<Guid>();

    private static List<DayOffSessionResponse> Describe(
        List<StudySession> sessions,
        Dictionary<Guid, Topic> topics,
        DateOnly today) =>
    [
        .. sessions
            .Where(session => !session.IsAbandonedExtra(today))
            .OrderBy(session => session.Date)
            .ThenBy(session => session.StartsAt)
            .Select(session =>
            {
                var topic = session.TopicId is { } topicId ? topics[topicId] : null;
                return new DayOffSessionResponse(
                    session.Date,
                    session.StartsAt,
                    session.EndsAt,
                    session.Kind,
                    topic?.Slug,
                    topic?.Name,
                    topic?.Subject.Name,
                    session.StartedAt is not null,
                    session.CompletedAt is not null,
                    session.IsExtra);
            }),
    ];
}
