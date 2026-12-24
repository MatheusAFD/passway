using Passway.Domain.ExamNotices;

namespace Passway.Domain.Tests;

[TestClass]
public sealed class NoticeAnswerCheckerTests
{
    private static readonly NoticeCut Cut = new(
        "Técnico",
        [
            new NoticeSubject("1", "Língua Portuguesa", NoticePart.Common, IsConditionUnclear: false,
                [new NoticeItem("1.1", "1 Crase."), new NoticeItem("1.2", "2 Pontuação.")]),
        ],
        []);

    [TestMethod]
    public void Check_KnownTopic_IsTheSame()
    {
        Assert.AreEqual(
            new TopicMatch(TopicMatchKind.Same, "crase", null, null),
            CheckOne(new NoticeAnswer("1.1", "same", "crase", "ignored", "ignored")));
    }

    [TestMethod]
    public void Check_Similar_KeepsTheLinkTheNameAndWhatChanges()
    {
        Assert.AreEqual(
            new TopicMatch(TopicMatchKind.Similar, "crase", "Crase avançada", "cai também regência"),
            CheckOne(new NoticeAnswer("1.1", "similar", "crase", " Crase  avançada ", "cai também\nregência")));
    }

    [TestMethod]
    [DataRow("same")]
    [DataRow("similar")]
    public void Check_TopicThatIsNotOnTheList_IsNew(string match)
    {
        Assert.AreEqual(
            new TopicMatch(TopicMatchKind.New, null, "Crase avançada", null),
            CheckOne(new NoticeAnswer("1.1", match, "invented", "Crase avançada", "muda algo")));
    }

    [TestMethod]
    [DataRow("same", "invented", null)]
    [DataRow("new", null, " ")]
    [DataRow("other", "crase", "Crase")]
    public void Check_AnswerThatSaysNothing_LeavesTheItemOut(string match, string? slug, string? name)
    {
        Assert.IsFalse(Check(new NoticeAnswer("1.1", match, slug, name, null)).ContainsKey("1.1"));
    }

    [TestMethod]
    public void Check_SimilarWithoutWhatChanges_IsNew()
    {
        Assert.AreEqual(
            new TopicMatch(TopicMatchKind.New, null, "Crase avançada", null),
            CheckOne(new NoticeAnswer("1.1", "similar", "crase", "Crase avançada", null)));
    }

    [TestMethod]
    public void Check_UnknownItem_IsDropped()
    {
        Assert.IsEmpty(Check(new NoticeAnswer("9.9", "same", "crase", null, null)));
    }

    [TestMethod]
    public void Check_RepeatedTopicInAnItem_CountsOnce()
    {
        var checkedMatches = Check(
            new NoticeAnswer("1.1", "same", "crase", null, null),
            new NoticeAnswer("1.1", "same", "crase", null, null),
            new NoticeAnswer("1.1", "new", null, "Regência", null),
            new NoticeAnswer("1.1", "new", null, "regencia", null));

        Assert.HasCount(2, checkedMatches["1.1"]);
    }

    [TestMethod]
    public void Check_LongTexts_AreCut()
    {
        var match = CheckOne(new NoticeAnswer("1.1", "similar", "crase", new string('a', 500), new string('b', 500)));

        Assert.AreEqual(NoticeAnswerChecker.MaxNameLength, match.Name!.Length);
        Assert.AreEqual(NoticeAnswerChecker.MaxDifferenceLength, match.Difference!.Length);
    }

    [TestMethod]
    public void Check_LongName_IsNotCutInTheMiddleOfALetter()
    {
        var name = string.Concat(new string('a', NoticeAnswerChecker.MaxNameLength - 2), "🎓🎓");

        var match = CheckOne(new NoticeAnswer("1.1", "new", null, name, null));

        Assert.IsTrue(match.Name!.IsNormalized());
    }

    private static TopicMatch CheckOne(NoticeAnswer answer) => Assert.ContainsSingle(Check(answer)["1.1"]);

    private static IReadOnlyDictionary<string, IReadOnlyList<TopicMatch>> Check(params NoticeAnswer[] answers) =>
        NoticeAnswerChecker.Check(Cut, answers, new HashSet<string> { "crase" });
}
