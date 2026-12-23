using Passway.Domain.StudyPlans;

namespace Passway.Domain.Tests;

[TestClass]
public sealed class SessionQuestionCountTests
{
    private static readonly Guid Portuguese = Guid.NewGuid();
    private static readonly SessionTopic Crase = new(Guid.NewGuid(), Portuguese);
    private static readonly SessionTopic Syntax = new(Guid.NewGuid(), Portuguese);
    private static readonly SessionTopic Acts = new(Guid.NewGuid(), Guid.NewGuid());

    [TestMethod]
    [DataRow(1, 1, 1, 3, 2)]
    [DataRow(5, 1, 1, 3, 0)]
    [DataRow(2, 0, 0, 2, 0)]
    [DataRow(0, 1, 1, 2, 2)]
    [DataRow(0, 0, 0, 0, 0)]
    public void Estimate_SessionWithTopic_CountsTheTopicFirstAndThenTheOthers(
        int inTopic, int sameSubject, int mistakes, int total, int outsideTopic)
    {
        var count = SessionQuestionCount.Estimate(
            minutes: 15,
            Crase,
            [new(Crase, inTopic, Wrong: 0), new(Syntax, sameSubject, Wrong: 0), new(Acts, Available: 9, mistakes)]);

        Assert.AreEqual(new SessionQuestionCount(total, outsideTopic), count);
    }

    [TestMethod]
    public void Estimate_WithoutTopic_CountsOnlyMistakes()
    {
        var count = SessionQuestionCount.Estimate(
            minutes: 15, topic: null, [new(Crase, Available: 9, Wrong: 1), new(Acts, Available: 9, Wrong: 1)]);

        Assert.AreEqual(new SessionQuestionCount(Total: 2, OutsideTopic: 0), count);
    }

    [TestMethod]
    [DataRow(15)]
    [DataRow(40)]
    [DataRow(60)]
    public void Estimate_AnyTopic_GivesWhatChoosingWouldGive(int minutes)
    {
        SessionQuestion[] questions =
        [
            Question(Crase, QuestionState.Right),
            Question(Crase, QuestionState.Wrong),
            Question(Syntax, QuestionState.New),
            Question(Syntax, QuestionState.Wrong),
            Question(Syntax, QuestionState.Right),
            Question(Acts, QuestionState.New),
            Question(Acts, QuestionState.Wrong),
        ];
        TopicSupply[] supplies =
            [new(Crase, Available: 2, Wrong: 1), new(Syntax, Available: 3, Wrong: 1), new(Acts, Available: 2, Wrong: 1)];

        foreach (var topic in new[] { Crase, Syntax, Acts, null })
        {
            var chosen = SessionQuestions.Choose(minutes, topic, questions);

            Assert.AreEqual(
                new SessionQuestionCount(chosen.Ids.Count, chosen.OutsideTopicCount),
                SessionQuestionCount.Estimate(minutes, topic, supplies));
        }
    }

    private static SessionQuestion Question(SessionTopic topic, QuestionState state) => new(Guid.NewGuid(), topic, state);
}
