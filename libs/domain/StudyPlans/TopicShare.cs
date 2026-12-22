namespace Passway.Domain.StudyPlans;

public static class TopicShare
{
    public static IReadOnlyDictionary<Guid, decimal> Calculate(IReadOnlyList<SubjectTopics> subjects)
    {
        Dictionary<Guid, decimal> shares = [];
        foreach (var subject in subjects)
        {
            var topicIds = subject.TopicIds.Distinct().ToList();
            foreach (var topicId in topicIds)
            {
                shares[topicId] = shares.GetValueOrDefault(topicId) + (subject.Share / topicIds.Count);
            }
        }

        return shares;
    }
}
