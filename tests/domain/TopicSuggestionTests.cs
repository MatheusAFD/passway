using Passway.Domain.StudyPlans;

namespace Passway.Domain.Tests;

[TestClass]
public sealed class TopicSuggestionTests
{
    private static readonly DateOnly Today = new(2027, 5, 15);

    [TestMethod]
    public void Choose_SeveralTopics_TakesTheHighestPriorityToday()
    {
        var light = Topic(0.1m, Today.AddDays(120));
        var heavy = Topic(0.4m, Today.AddDays(120));

        Assert.AreEqual(heavy, TopicSuggestion.Choose([light, heavy], Today));
    }

    [TestMethod]
    public void Choose_SamePriority_TakesTheFirst()
    {
        var first = Topic(0.2m, examDate: null);

        Assert.AreEqual(first, TopicSuggestion.Choose([first, Topic(0.2m, examDate: null)], Today));
    }

    [TestMethod]
    public void Choose_OnTheExamDay_StillSuggestsATopic()
    {
        var topic = Topic(0.2m, Today);

        Assert.AreEqual(topic, TopicSuggestion.Choose([topic], Today));
    }

    [TestMethod]
    public void Choose_WithoutTopics_IsNull()
    {
        Assert.IsNull(TopicSuggestion.Choose([], Today));
    }

    [TestMethod]
    [DataRow(0, 0, TopicReason.NotPracticed)]
    [DataRow(5, 3, TopicReason.HasMistakes)]
    [DataRow(5, 5, TopicReason.ExamWeight)]
    public void Explain_Topic_SaysWhyItWasChosen(int answered, int correct, TopicReason expected)
    {
        Assert.AreEqual(expected, TopicSuggestion.Explain(answered, correct));
    }

    private static PlanTopic Topic(decimal share, DateOnly? examDate) => new(
        Guid.NewGuid(),
        Guid.NewGuid(),
        [new ExamDemand(examDate, share, StudyPriority.Normal)],
        Answered: 0,
        Correct: 0,
        SessionCount: 0);
}
