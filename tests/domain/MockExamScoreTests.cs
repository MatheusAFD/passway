using Passway.Domain.MockExams;

namespace Passway.Domain.Tests;

[TestClass]
public sealed class MockExamScoreTests
{
    private static readonly ScoredQuestion Correct = new(1m, Choice: "C", CorrectChoice: "C", IsVoided: false);
    private static readonly ScoredQuestion Wrong = new(1m, Choice: "E", CorrectChoice: "C", IsVoided: false);
    private static readonly ScoredQuestion Blank = new(1m, Choice: null, CorrectChoice: "C", IsVoided: false);

    [TestMethod]
    public void Calculate_WithPenalty_DiscountsOnlyWrongOnes()
    {
        var score = MockExamScore.Calculate([Correct, Correct, Correct, Wrong, Blank], penalty: 1m);

        Assert.AreEqual(new MockExamScore(2m, 5m, Correct: 3, Wrong: 1, Blank: 1, Voided: 0), score);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("C")]
    [DataRow("E")]
    public void Calculate_VoidedQuestion_PaysWhateverTheChoice(string? choice)
    {
        var score = MockExamScore.Calculate([new(1m, choice, CorrectChoice: "C", IsVoided: true)], penalty: 1m);

        Assert.AreEqual(new MockExamScore(1m, 1m, Correct: 0, Wrong: 0, Blank: 0, Voided: 1), score);
    }

    [TestMethod]
    public void Calculate_MoreWrongThanCorrect_IsNegative()
    {
        Assert.AreEqual(-1m, MockExamScore.Calculate([Correct, Wrong, Wrong], penalty: 1m).Points);
    }

    [TestMethod]
    public void Calculate_WithoutPenalty_IgnoresWrongOnes()
    {
        Assert.AreEqual(1m, MockExamScore.Calculate([Correct, Wrong, Wrong], penalty: 0m).Points);
    }

    [TestMethod]
    public void Calculate_DifferentPoints_UsesEachQuestionsOwn()
    {
        var score = MockExamScore.Calculate(
            [Correct with { Points = 2m }, Wrong with { Points = 1.5m }], penalty: 0.5m);

        Assert.AreEqual(1.25m, score.Points);
        Assert.AreEqual(3.5m, score.MaxPoints);
    }

    [TestMethod]
    public void Calculate_NoQuestions_IsZero()
    {
        Assert.AreEqual(
            new MockExamScore(0m, 0m, Correct: 0, Wrong: 0, Blank: 0, Voided: 0),
            MockExamScore.Calculate([], penalty: 1m));
    }
}
