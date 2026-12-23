using Passway.Domain.StudyPlans;

namespace Passway.Domain.Tests;

[TestClass]
public sealed class SessionQuestionsTests
{
    private const int MinutesForThree = 15;

    private static readonly Guid Portuguese = Guid.NewGuid();
    private static readonly Guid Law = Guid.NewGuid();
    private static readonly SessionTopic Crase = new(Guid.NewGuid(), Portuguese);
    private static readonly SessionTopic Syntax = new(Guid.NewGuid(), Portuguese);
    private static readonly SessionTopic Acts = new(Guid.NewGuid(), Law);

    [TestMethod]
    public void Choose_EnoughInTheTopic_TakesNewThenWrongThenRight()
    {
        var right = Question(Crase, QuestionState.Right);
        var wrong = Question(Crase, QuestionState.Wrong);
        var isNew = Question(Crase, QuestionState.New);

        var chosen = SessionQuestions.Choose(MinutesForThree, Crase, [right, wrong, isNew, Question(Acts, QuestionState.Wrong)]);

        AssertChosen(chosen, outsideTopicCount: 0, isNew, wrong, right);
    }

    [TestMethod]
    public void Choose_TooFewInTheTopic_CompletesWithMistakesThenTheSameSubject()
    {
        var sameSubject = Question(Syntax, QuestionState.New);
        var mistake = Question(Acts, QuestionState.Wrong);
        var inTopic = Question(Crase, QuestionState.Right);

        var chosen = SessionQuestions.Choose(MinutesForThree, Crase, [sameSubject, mistake, inTopic]);

        AssertChosen(chosen, outsideTopicCount: 2, inTopic, mistake, sameSubject);
    }

    [TestMethod]
    public void Choose_SameSubject_TakesNewOnesFirst()
    {
        var right = Question(Syntax, QuestionState.Right);
        var isNew = Question(Syntax, QuestionState.New);

        var chosen = SessionQuestions.Choose(MinutesForThree, Crase, [right, isNew]);

        AssertChosen(chosen, outsideTopicCount: 2, isNew, right);
    }

    [TestMethod]
    public void Choose_AnotherSubjectWithoutMistakes_IsLeftOut()
    {
        var chosen = SessionQuestions.Choose(
            MinutesForThree, Crase, [Question(Acts, QuestionState.New), Question(Acts, QuestionState.Right)]);

        AssertChosen(chosen, outsideTopicCount: 0);
    }

    [TestMethod]
    public void Choose_WithoutTopic_TakesOnlyMistakes()
    {
        var mistake = Question(Acts, QuestionState.Wrong);

        var chosen = SessionQuestions.Choose(MinutesForThree, topic: null, [Question(Crase, QuestionState.New), mistake]);

        AssertChosen(chosen, outsideTopicCount: 0, mistake);
    }

    [TestMethod]
    [DataRow(15, 3)]
    [DataRow(40, 8)]
    [DataRow(50, 10)]
    [DataRow(60, 12)]
    public void Choose_ManyQuestions_KeepsTheirOrderAndStopsAtTheTime(int minutes, int expected)
    {
        SessionQuestion[] questions =
            [.. Enumerable.Range(0, 20).Select(_ => Question(Crase, QuestionState.New))];

        var chosen = SessionQuestions.Choose(minutes, Crase, questions);

        AssertChosen(chosen, outsideTopicCount: 0, questions[..expected]);
    }

    private static SessionQuestion Question(SessionTopic topic, QuestionState state) =>
        new(Guid.NewGuid(), topic, state);

    private static void AssertChosen(SessionQuestions chosen, int outsideTopicCount, params SessionQuestion[] expected)
    {
        CollectionAssert.AreEqual(expected.Select(question => question.Id).ToArray(), chosen.Ids.ToArray());
        Assert.AreEqual(outsideTopicCount, chosen.OutsideTopicCount);
    }
}
