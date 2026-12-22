using Passway.Domain.StudyPlans;

namespace Passway.Domain.Tests;

[TestClass]
public sealed class ExamForecastTests
{
    private static readonly DateOnly Monday = new(2027, 3, 1);
    private static readonly StudyRoutine OncePerWeek =
        new([new(DayOfWeek.Wednesday, new(19, 0), new(19, 50))], []);

    private static readonly PlanTopic Light = Topic(0.1m);
    private static readonly PlanTopic Middle = Topic(0.25m);
    private static readonly PlanTopic Heavy = Topic(0.6m);

    [TestMethod]
    public void GetCoveredTopics_NotEnoughTime_CoversTheHeaviest()
    {
        var covered = ExamForecast.GetCoveredTopics(
            OncePerWeek, [Light, Middle, Heavy], new HashSet<Guid>(), Monday, Monday.AddDays(14));

        CollectionAssert.AreEquivalent(new[] { Heavy.Id }, covered.ToArray());
    }

    [TestMethod]
    [DataRow(15, 1)]
    [DataRow(16, 1)]
    [DataRow(17, 2)]
    public void GetCoveredTopics_StopsBeforeTheExamDay(int daysUntilExam, int expected)
    {
        var covered = ExamForecast.GetCoveredTopics(
            OncePerWeek, [Topic(0.5m), Topic(0.5m), Topic(0.5m)], new HashSet<Guid>(), Monday.AddDays(7), Monday.AddDays(daysUntilExam));

        Assert.HasCount(expected, covered);
    }

    [TestMethod]
    public void GetCoveredTopics_AlreadyStudied_CountsOnlyTopicsOfTheExamNotice()
    {
        var covered = ExamForecast.GetCoveredTopics(
            OncePerWeek, [Light, Heavy], new HashSet<Guid> { Light.Id, Guid.CreateVersion7() }, Monday, Monday);

        CollectionAssert.AreEquivalent(new[] { Light.Id }, covered.ToArray());
    }

    [TestMethod]
    public void GetCoveredTopics_LongPreparation_CoversEverything()
    {
        PlanTopic[] topics = [.. Enumerable.Range(1, 80).Select(index => Topic(1m / index))];

        var covered = ExamForecast.GetCoveredTopics(
            OncePerWeek, topics, new HashSet<Guid>(), Monday, Monday.AddYears(20));

        Assert.HasCount(80, covered);
    }

    private static PlanTopic Topic(decimal share) =>
        new(Guid.CreateVersion7(), Guid.CreateVersion7(), share, Answered: 0, Correct: 0, SessionCount: 0);
}
