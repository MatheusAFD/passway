using Passway.Domain.StudyPlans;

namespace Passway.Domain.Tests;

[TestClass]
public sealed class ExamForecastTests
{
    private static readonly DateOnly Monday = new(2027, 3, 1);
    private static readonly DateOnly Wednesday = Monday.AddDays(2);
    private static readonly IReadOnlyDictionary<Guid, DateOnly> NothingYet = new Dictionary<Guid, DateOnly>();
    private static readonly StudyRoutine OncePerWeek =
        new([new(DayOfWeek.Wednesday, new(19, 0), new(19, 50))], []);

    [TestMethod]
    public void GetStudyDates_NotEnoughTime_CoversTheHeaviest()
    {
        var examDate = Monday.AddDays(14);
        var heavy = Topic(0.6m, examDate);

        var dates = ExamForecast.GetStudyDates(
            OncePerWeek, [Topic(0.1m, examDate), Topic(0.25m, examDate), heavy], NothingYet, Monday);

        Assert.AreEqual(new(heavy.Id, Wednesday), Assert.ContainsSingle(dates));
    }

    [TestMethod]
    [DataRow(15, 1)]
    [DataRow(16, 1)]
    [DataRow(17, 2)]
    public void GetStudyDates_StopsBeforeTheExamDay(int daysUntilExam, int expected)
    {
        var examDate = Monday.AddDays(daysUntilExam);

        var dates = ExamForecast.GetStudyDates(
            OncePerWeek,
            [Topic(0.5m, examDate), Topic(0.5m, examDate), Topic(0.5m, examDate)],
            NothingYet,
            Monday.AddDays(7));

        Assert.HasCount(expected, dates);
    }

    [TestMethod]
    public void GetStudyDates_AlreadyPlanned_KeepsItsDate()
    {
        var planned = Topic(0.1m, Monday.AddDays(8));
        var other = Topic(0.6m, Monday.AddDays(8));
        Dictionary<Guid, DateOnly> alreadyPlanned = new() { [planned.Id] = Monday.AddDays(-3) };

        var dates = ExamForecast.GetStudyDates(OncePerWeek, [planned, other], alreadyPlanned, Monday);

        Assert.AreEqual(Monday.AddDays(-3), dates[planned.Id]);
        Assert.AreEqual(Wednesday, dates[other.Id]);
    }

    [TestMethod]
    public void GetStudyDates_LongPreparation_CoversEverything()
    {
        PlanTopic[] topics = [.. Enumerable.Range(1, 80).Select(index => Topic(1m / index, Monday.AddYears(20)))];

        Assert.HasCount(80, ExamForecast.GetStudyDates(OncePerWeek, topics, NothingYet, Monday));
    }

    [TestMethod]
    public void GetStudyDates_TwoExams_ShareTheSameHours()
    {
        var soon = Topic(0.5m, Monday.AddDays(7));
        var later = Topic(0.5m, Monday.AddDays(120));

        var dates = ExamForecast.GetStudyDates(OncePerWeek, [later, soon], NothingYet, Monday);

        Assert.AreEqual(Wednesday, dates[soon.Id]);
        Assert.AreEqual(Wednesday.AddDays(7), dates[later.Id]);
    }

    [TestMethod]
    public void GetStudyDates_SharedTopicStudiedAfterTheFirstExam_HasTheLaterDate()
    {
        var first = Monday.AddDays(7);
        var heavy = Topic(0.9m, first);
        var shared = new PlanTopic(
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            [new(first, 0.1m, StudyPriority.Normal), new(Monday.AddDays(120), 0.1m, StudyPriority.Normal)],
            Answered: 0,
            Correct: 0,
            SessionCount: 0);

        var dates = ExamForecast.GetStudyDates(OncePerWeek, [shared, heavy], NothingYet, Monday);

        Assert.IsLessThan(first, dates[heavy.Id]);
        Assert.IsGreaterThan(first, dates[shared.Id]);
    }

    [TestMethod]
    [Timeout(10_000, CooperativeCancellation = false)]
    public void GetStudyDates_OnlyUndatedTopicsLeft_Finishes()
    {
        var dated = Topic(0.5m, Monday.AddDays(7));
        StudyRoutine noTime = new([], []);

        Assert.IsEmpty(ExamForecast.GetStudyDates(noTime, [dated, Topic(0.5m, examDate: null)], NothingYet, Monday));
        Assert.IsEmpty(ExamForecast.GetStudyDates(OncePerWeek, [Topic(0.5m, examDate: null)], NothingYet, Monday));
    }

    private static PlanTopic Topic(decimal share, DateOnly? examDate) => new(
        Guid.CreateVersion7(),
        Guid.CreateVersion7(),
        [new ExamDemand(examDate, share, StudyPriority.Normal)],
        Answered: 0,
        Correct: 0,
        SessionCount: 0);
}
