namespace Passway.Domain.Tests;

[TestClass]
public sealed class ExamShareTests
{
    [TestMethod]
    public void Calculate_DifferentWeights_ReturnsShareOfTotalPoints()
    {
        var shares = ExamShare.Calculate([new(1m, 20), new(2m, 30)]);

        CollectionAssert.AreEqual(new[] { 0.25m, 0.75m }, shares.ToArray());
    }

    [TestMethod]
    public void Calculate_NoQuestionCounts_SplitsEqually()
    {
        var shares = ExamShare.Calculate([new(1m, 0), new(3m, 0)]);

        CollectionAssert.AreEqual(new[] { 0.5m, 0.5m }, shares.ToArray());
    }

    [TestMethod]
    public void Calculate_NoSubjects_ReturnsEmpty()
    {
        Assert.IsEmpty(ExamShare.Calculate([]));
    }

    [TestMethod]
    [DataRow(0, 10)]
    [DataRow(-1, 10)]
    [DataRow(1, -1)]
    public void Calculate_InvalidInput_Throws(int weight, int questionCount)
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => ExamShare.Calculate([new(weight, questionCount)]));
    }
}
