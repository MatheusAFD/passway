using Passway.Domain.MockExams;

namespace Passway.Domain.Tests;

[TestClass]
public sealed class SubjectQuotaTests
{
    private const int Plenty = 100;

    [TestMethod]
    [DataRow(30, new[] { 60, 30, 30 }, new[] { 15, 8, 7 }, DisplayName = "Tie goes to the first subject")]
    [DataRow(12, new[] { 60, 30, 30 }, new[] { 6, 3, 3 }, DisplayName = "Exact proportion")]
    [DataRow(10, new[] { 18, 16, 16 }, new[] { 4, 3, 3 }, DisplayName = "Largest fraction first")]
    [DataRow(5, new[] { 10, 0 }, new[] { 5, 0 }, DisplayName = "Subject without questions in the exam")]
    public void Allocate_EnoughQuestions_FollowsTheExam(int size, int[] questionCounts, int[] expected)
    {
        var quotas = SubjectQuota.Allocate(
            size, [.. questionCounts.Select(count => new SubjectSupply(count, Plenty))]);

        CollectionAssert.AreEqual(expected, quotas.ToArray());
    }

    [TestMethod]
    public void Allocate_SubjectRunsOut_PassesItsPlacesOn()
    {
        var quotas = SubjectQuota.Allocate(12, [new(20, 1), new(20, Plenty), new(20, Plenty)]);

        CollectionAssert.AreEqual(new[] { 1, 6, 5 }, quotas.ToArray());
    }

    [TestMethod]
    public void Allocate_FewerQuestionsThanAsked_TakesAll()
    {
        var quotas = SubjectQuota.Allocate(30, [new(20, 3), new(0, 2)]);

        CollectionAssert.AreEqual(new[] { 3, 2 }, quotas.ToArray());
    }
}
