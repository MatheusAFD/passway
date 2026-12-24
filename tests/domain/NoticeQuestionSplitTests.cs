using Passway.Domain.ExamNotices;

namespace Passway.Domain.Tests;

[TestClass]
public sealed class NoticeQuestionSplitTests
{
    private static readonly NoticeSubject[] Subjects =
    [
        Subject("1", NoticePart.Common),
        Subject("2", NoticePart.Common),
        Subject("3", NoticePart.Common),
        Subject("4", NoticePart.Specific),
    ];

    [TestMethod]
    public void Split_OnlyTotals_DividesEachPartEvenly()
    {
        var counts = Split(Subjects, common: 50, specific: 70);

        CollectionAssert.AreEqual(new int?[] { 17, 17, 16, 70 }, counts.Select(count => count.Count).ToArray());
        Assert.IsTrue(counts.All(count => count.IsEstimated));
    }

    [TestMethod]
    public void Split_KnownSubject_KeepsItsCountAndDividesTheRest()
    {
        var known = new Dictionary<string, NoticeSubjectRules> { ["1"] = new(20, null) };

        var counts = Split(Subjects, common: 50, specific: 70, known);

        CollectionAssert.AreEqual(new int?[] { 20, 15, 15, 70 }, counts.Select(count => count.Count).ToArray());
        CollectionAssert.AreEqual(
            new[] { false, true, true, true },
            counts.Select(count => count.IsEstimated).ToArray());
    }

    [TestMethod]
    public void Split_WithoutTotals_LeavesTheCountsEmpty()
    {
        var counts = Split(Subjects, common: null, specific: 70);

        CollectionAssert.AreEqual(new int?[] { null, null, null, 70 }, counts.Select(count => count.Count).ToArray());
        Assert.IsFalse(counts[0].IsEstimated);
    }

    [TestMethod]
    public void Split_KnownCountsAboveTheTotal_LeavesTheRestEmpty()
    {
        var known = new Dictionary<string, NoticeSubjectRules> { ["1"] = new(60, null) };

        var counts = Split(Subjects, common: 50, specific: 70, known);

        CollectionAssert.AreEqual(new int?[] { 60, null, null, 70 }, counts.Select(count => count.Count).ToArray());
    }

    [TestMethod]
    public void Split_PagesChosenByHand_DividesTheWholeExam()
    {
        NoticeSubject[] subjects = [Subject("1", NoticePart.Specific), Subject("2", NoticePart.Specific)];

        var counts = Split(subjects, common: 50, specific: 70);

        CollectionAssert.AreEqual(new int?[] { 60, 60 }, counts.Select(count => count.Count).ToArray());
    }

    private static NoticeSubject Subject(string id, NoticePart part) => new(id, $"Matéria {id}", part, false, []);

    private static IReadOnlyList<SubjectQuestionCount> Split(
        IReadOnlyList<NoticeSubject> subjects,
        int? common,
        int? specific,
        Dictionary<string, NoticeSubjectRules>? known = null) =>
        NoticeQuestionSplit.Split(
            subjects,
            NoticeRules.Empty with { CommonQuestionCount = common, SpecificQuestionCount = specific },
            known ?? []);
}
