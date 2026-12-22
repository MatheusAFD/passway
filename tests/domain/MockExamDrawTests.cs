using Passway.Domain.MockExams;

namespace Passway.Domain.Tests;

[TestClass]
public sealed class MockExamDrawTests
{
    private static readonly DateTimeOffset Now = new(2027, 3, 1, 12, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public void Draw_SomeAnswered_TakesNewOnesThenTheOldest()
    {
        var recent = new QuestionCandidate(Guid.NewGuid(), Now);
        var old = new QuestionCandidate(Guid.NewGuid(), Now.AddDays(-30));
        var neverAnswered = new QuestionCandidate(Guid.NewGuid(), LastAnsweredAt: null);

        var drawn = MockExamDraw.Draw(2, [new(10, [recent, old, neverAnswered])], new Random(1));

        CollectionAssert.AreEquivalent(new[] { neverAnswered.Id, old.Id }, drawn[0].ToArray());
    }

    [TestMethod]
    public void Draw_QuestionInTwoSubjects_AppearsOnlyInTheFirst()
    {
        var shared = new QuestionCandidate(Guid.NewGuid(), LastAnsweredAt: null);
        var other = new QuestionCandidate(Guid.NewGuid(), LastAnsweredAt: null);

        var drawn = MockExamDraw.Draw(4, [new(10, [shared]), new(10, [shared, other])], new Random(1));

        CollectionAssert.AreEqual(new[] { shared.Id }, drawn[0].ToArray());
        CollectionAssert.AreEqual(new[] { other.Id }, drawn[1].ToArray());
    }

    [TestMethod]
    public void Draw_SeveralNewQuestions_DependsOnlyOnTheRandomSource()
    {
        List<QuestionCandidate> newQuestions =
            [.. Enumerable.Range(0, 50).Select(_ => new QuestionCandidate(Guid.NewGuid(), LastAnsweredAt: null))];
        SubjectCandidates[] subjects = [new(10, newQuestions)];

        var first = MockExamDraw.Draw(5, subjects, new Random(1))[0].ToHashSet();

        Assert.IsTrue(first.SetEquals(MockExamDraw.Draw(5, subjects, new Random(1))[0]));
        Assert.IsFalse(first.SetEquals(MockExamDraw.Draw(5, subjects, new Random(2))[0]));
    }
}
