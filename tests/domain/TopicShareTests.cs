using Passway.Domain.StudyPlans;

namespace Passway.Domain.Tests;

[TestClass]
public sealed class TopicShareTests
{
    private static readonly Guid Crase = Guid.CreateVersion7();
    private static readonly Guid Syntax = Guid.CreateVersion7();

    [TestMethod]
    public void Calculate_SplitsTheSubjectEquallyAndAddsRepeatedTopics()
    {
        var shares = TopicShare.Calculate([new(0.6m, [Crase, Syntax, Crase]), new(0.4m, [Crase])]);

        Assert.AreEqual(0.7m, shares[Crase]);
        Assert.AreEqual(0.3m, shares[Syntax]);
    }

    [TestMethod]
    public void Calculate_SubjectWithoutTopics_IsIgnored()
    {
        Assert.IsEmpty(TopicShare.Calculate([new(1m, [])]));
    }
}
