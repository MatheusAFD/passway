using Passway.Domain.StudyPlans;

namespace Passway.Domain.Tests;

[TestClass]
public sealed class StudiedShareTests
{
    private static readonly Guid Crase = Guid.NewGuid();
    private static readonly Guid Syntax = Guid.NewGuid();
    private static readonly Guid Acts = Guid.NewGuid();

    [TestMethod]
    public void Calculate_AddsTheStudiedPartOfEachSubject()
    {
        var share = StudiedShare.Calculate([new(0.25m, [Crase, Syntax]), new(0.75m, [Acts])], new HashSet<Guid> { Crase, Acts });

        Assert.AreEqual(0.875m, share);
    }

    [TestMethod]
    public void Calculate_TopicRepeatedInTheSubject_CountsOnce() =>
        Assert.AreEqual(0.5m, StudiedShare.Calculate([new(1m, [Crase, Syntax, Crase])], new HashSet<Guid> { Crase }));

    [TestMethod]
    public void Calculate_SubjectWithoutTopics_CountsAsNotStudied() =>
        Assert.AreEqual(0.4m, StudiedShare.Calculate([new(0.6m, []), new(0.4m, [Crase])], new HashSet<Guid> { Crase }));

    [TestMethod]
    public void Calculate_EverythingStudied_IsExactlyOne() =>
        Assert.AreEqual(
            1m,
            StudiedShare.Calculate(
                [new(1m / 3, [Crase, Syntax, Acts]), new(1m / 3, [Syntax]), new(1m / 3, [Acts])],
                new HashSet<Guid> { Crase, Syntax, Acts }));
}
