namespace Passway.Domain.StudyPlans;

public static class TopicSuggestion
{
    public static PlanTopic? Choose(IReadOnlyList<PlanTopic> topics, DateOnly today) =>
        topics.MaxBy(topic => topic.GetPriority(today));

    public static TopicReason Explain(int answered, int correct)
    {
        if (answered == 0)
        {
            return TopicReason.NotPracticed;
        }

        return correct < answered ? TopicReason.HasMistakes : TopicReason.ExamWeight;
    }
}
