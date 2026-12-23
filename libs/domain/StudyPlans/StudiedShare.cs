namespace Passway.Domain.StudyPlans;

public static class StudiedShare
{
    private const int ShareDecimals = 4;

    public static decimal Calculate(IReadOnlyList<SubjectTopics> subjects, IReadOnlySet<Guid> studiedTopicIds) =>
        Math.Round(subjects.Sum(subject => GetStudiedPart(subject, studiedTopicIds)), ShareDecimals);

    private static decimal GetStudiedPart(SubjectTopics subject, IReadOnlySet<Guid> studiedTopicIds)
    {
        var topicIds = subject.TopicIds.Distinct().ToList();

        return topicIds.Count == 0
            ? 0m
            : subject.Share * topicIds.Count(studiedTopicIds.Contains) / topicIds.Count;
    }
}
