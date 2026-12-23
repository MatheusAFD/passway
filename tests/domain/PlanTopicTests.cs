using System.Globalization;
using Passway.Domain.StudyPlans;

namespace Passway.Domain.Tests;

[TestClass]
public sealed class PlanTopicTests
{
    private static readonly DateOnly Today = new(2027, 5, 15);
    private static readonly DateOnly TecnicoExam = new(2027, 6, 14);
    private static readonly DateOnly AnalistaExam = new(2027, 9, 12);

    [TestMethod]
    [DataRow(9.375, 9.091, "Normal", "18.61")]
    [DataRow(8.333, 9.091, "Normal", "17.05")]
    [DataRow(9.375, null, "Normal", "14.06")]
    [DataRow(null, 9.091, "Normal", "4.55")]
    [DataRow(null, 9.091, "High", "9.09")]
    public void GetPriority_TwoExams_MatchesTheDesign(
        double? tecnicoShare, double? analistaShare, string analistaPriority, string expected)
    {
        List<ExamDemand> demands = [];
        if (tecnicoShare is { } tecnico)
        {
            demands.Add(new ExamDemand(TecnicoExam, (decimal)tecnico, StudyPriority.Normal));
        }

        if (analistaShare is { } analista)
        {
            demands.Add(new ExamDemand(AnalistaExam, (decimal)analista, Enum.Parse<StudyPriority>(analistaPriority)));
        }

        var priority = Topic([.. demands]).GetPriority(Today);

        Assert.AreEqual(expected, priority.ToString("F2", CultureInfo.InvariantCulture));
    }

    [TestMethod]
    [DataRow(1, 3)]
    [DataRow(29, 3)]
    [DataRow(30, 3)]
    [DataRow(45, 2)]
    [DataRow(60, 1.5)]
    [DataRow(90, 1)]
    [DataRow(120, 1)]
    public void GetPriority_CloserExam_IsMoreUrgent(int daysLeft, double urgency)
    {
        var topic = Topic(new ExamDemand(Today.AddDays(daysLeft), Share: 2m, StudyPriority.Normal));

        Assert.AreEqual((decimal)urgency, topic.GetPriority(Today));
    }

    [TestMethod]
    public void GetPriority_WithoutDate_HasUrgencyOfOne()
    {
        var topic = Topic(new ExamDemand(ExamDate: null, Share: 2m, StudyPriority.Normal));

        Assert.AreEqual(1m, topic.GetPriority(Today));
        Assert.AreEqual(1m, topic.GetPriority(Today.AddYears(10)));
    }

    [TestMethod]
    public void GetPriority_HighNotice_CountsTwice()
    {
        var normal = Topic(new ExamDemand(AnalistaExam, Share: 2m, StudyPriority.Normal));
        var high = Topic(new ExamDemand(AnalistaExam, Share: 2m, StudyPriority.High));

        Assert.AreEqual(2 * normal.GetPriority(Today), high.GetPriority(Today));
    }

    [TestMethod]
    public void GetPriority_FromTheExamDayOn_IgnoresThatExam()
    {
        var topic = Topic(
            new ExamDemand(TecnicoExam, Share: 2m, StudyPriority.Normal),
            new ExamDemand(ExamDate: null, Share: 4m, StudyPriority.Normal));

        Assert.AreEqual(5m, topic.GetPriority(TecnicoExam.AddDays(-1)));
        Assert.AreEqual(2m, topic.GetPriority(TecnicoExam));
    }

    [TestMethod]
    public void GetPriority_OneNotice_KeepsTheOrderOfShareMasteryAndSessions()
    {
        (decimal Share, int Answered, int Correct, int SessionCount)[] cases =
        [
            (0.1m, 0, 0, 0),
            (0.2m, 0, 0, 1),
            (0.3m, 0, 0, 2),
            (1m / 3, 0, 0, 0),
            (1m / 6, 4, 0, 0),
            (0.25m, 10, 9, 0),
            (1m / 7, 3, 1, 1),
            (2m / 7, 3, 1, 3),
        ];
        var expected = Order(cases, item =>
            item.Share * (1 - ((item.Correct + 1m) / (item.Answered + 2m))) / (item.SessionCount + 1));

        for (var daysLeft = 1; daysLeft <= 120; daysLeft++)
        {
            foreach (var priority in Enum.GetValues<StudyPriority>())
            {
                var actual = Order(cases, item => new PlanTopic(
                    Guid.Empty,
                    Guid.Empty,
                    [new ExamDemand(Today.AddDays(daysLeft), item.Share, priority)],
                    item.Answered,
                    item.Correct,
                    item.SessionCount).GetPriority(Today));

                CollectionAssert.AreEqual(expected, actual, $"{daysLeft} days left, {priority}");
            }
        }
    }

    private static T[] Order<T>(T[] items, Func<T, decimal> getPriority) => [.. items.OrderByDescending(getPriority)];

    private static PlanTopic Topic(params ExamDemand[] demands) =>
        new(Guid.CreateVersion7(), Guid.CreateVersion7(), demands, Answered: 0, Correct: 0, SessionCount: 0);
}
