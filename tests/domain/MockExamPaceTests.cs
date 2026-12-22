using Passway.Domain.MockExams;

namespace Passway.Domain.Tests;

[TestClass]
public sealed class MockExamPaceTests
{
    [TestMethod]
    [DataRow(30, 53)]
    [DataRow(60, 105)]
    [DataRow(120, 210)]
    public void GetMinutes_PartOfTheExam_KeepsThePaceRoundedUp(int size, int expected)
    {
        Assert.AreEqual(expected, MockExamPace.GetMinutes(size, examMinutes: 210, examQuestions: 120));
    }
}
