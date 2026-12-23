namespace Passway.Domain.StudyPlans;

public sealed record SessionQuestionCount(int Total, int OutsideTopic)
{
    public static SessionQuestionCount Estimate(
        int minutes,
        SessionTopic? topic,
        IReadOnlyCollection<TopicSupply> supplies)
    {
        var inTopic = supplies.Where(supply => supply.Topic.Id == topic?.Id).Sum(supply => supply.Available);
        var outsideTopic = supplies
            .Where(supply => supply.Topic.Id != topic?.Id)
            .Sum(supply => supply.Topic.SubjectId == topic?.SubjectId ? supply.Available : supply.Wrong);
        var total = SessionSplit.For(minutes, inTopic + outsideTopic).QuestionCount;

        return new SessionQuestionCount(total, topic is null ? 0 : Math.Max(0, total - inTopic));
    }
}
