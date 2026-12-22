using Passway.Domain.StudyPlans;

namespace Passway.Domain.Tests;

[TestClass]
public sealed class SessionSplitTests
{
    [TestMethod]
    [DataRow(50, 99, 30, 10)]
    [DataRow(30, 99, 18, 6)]
    [DataRow(37, 99, 23, 7)]
    [DataRow(50, 3, 44, 3)]
    [DataRow(50, 0, 50, 0)]
    public void For_Session_SplitsReadingAndQuestions(int minutes, int available, int reading, int questions)
    {
        Assert.AreEqual(new SessionSplit(reading, questions), SessionSplit.For(minutes, available));
    }
}
