using Passway.Domain.StudyPlans;

namespace Passway.Domain.Tests;

[TestClass]
public sealed class WeekPlannerTests
{
    private static readonly DateOnly Monday = new(2027, 3, 1);
    private static readonly Guid Portuguese = Guid.CreateVersion7();
    private static readonly Guid Law = Guid.CreateVersion7();
    private static readonly PlanTopic Crase = Topic(Portuguese, 0.2m);
    private static readonly PlanTopic Syntax = Topic(Portuguese, 0.1m);
    private static readonly PlanTopic Acts = Topic(Law, 0.4m);
    private static readonly PlanTopic Bids = Topic(Law, 0.3m);

    [TestMethod]
    public void Plan_NoAnswers_StartsWithTheHeaviestTopics()
    {
        var sessions = Plan([Slot(0), Slot(1)], [Crase, Syntax, Acts, Bids]);

        AssertTopics([Acts, Bids], sessions);
    }

    [TestMethod]
    public void Plan_SameShare_PrefersWhatThePersonMisses()
    {
        var weak = Topic(Law, 0.2m) with { Answered = 4, Correct = 0 };
        var strong = Topic(Portuguese, 0.2m) with { Answered = 4, Correct = 4 };

        AssertTopics([weak], Plan([Slot(0)], [strong, Crase, weak]));
    }

    [TestMethod]
    public void Plan_OneRightAnswer_IsNotTreatedAsMastered()
    {
        var oneRight = Topic(Law, 0.31m) with { Answered = 1, Correct = 1 };

        AssertTopics([oneRight], Plan([Slot(0)], [Crase, oneRight]));
        AssertTopics([Crase], Plan([Slot(0)], [Crase, oneRight with { Demands = [Demand(0.29m)] }]));
    }

    [TestMethod]
    public void Plan_TopicAlreadyStudied_GivesWayToTheOthers()
    {
        AssertTopics([Bids], Plan([Slot(0)], [Acts with { SessionCount = 1 }, Bids]));
    }

    [TestMethod]
    public void Plan_HeavyTopic_ComesBackBeforeLightOnes()
    {
        var sessions = Plan([Slot(0), Slot(1)], [Topic(Law, 0.9m), Topic(Portuguese, 0.1m)]);

        Assert.AreEqual(sessions[0].TopicId, sessions[1].TopicId);
    }

    [TestMethod]
    public void Plan_SameDay_AlternatesSubjectsAndNeverRepeatsATopic()
    {
        var sessions = Plan([Slot(0, 8), Slot(0, 9)], [Crase, Acts, Bids]);

        AssertTopics([Acts, Crase], sessions);
    }

    [TestMethod]
    public void Plan_MoreSlotsThanTopicsInADay_LeavesTheRestFree()
    {
        var sessions = Plan([Slot(0, 8), Slot(0, 9), Slot(0, 10), Slot(1)], [Acts, Bids]);

        AssertTopics([Acts, Bids], sessions.Take(2));
        Assert.HasCount(3, sessions);
        Assert.AreEqual(Slot(1), sessions[2].Slot);
    }

    [TestMethod]
    public void Plan_ThreeSessions_EndsWithAReview()
    {
        var sessions = Plan([Slot(0), Slot(1), Slot(2)], [Acts, Bids, Crase]);

        Assert.IsNull(sessions[2].TopicId);
        Assert.AreEqual(Slot(2), sessions[2].Slot);
        Assert.IsNotNull(sessions[1].TopicId);
    }

    [TestMethod]
    public void Plan_MissedTopic_TakesTheNextSlotOnce()
    {
        ExistingSession[] existing =
        [
            new(Slot(0), Syntax.Id, IsCompleted: false),
            new(Slot(1), Syntax.Id, IsCompleted: false),
        ];

        var sessions = Plan([Slot(2), Slot(3)], [Acts, Bids, Crase, Syntax], existing, Monday.AddDays(2));

        AssertTopics([Syntax, Acts], sessions);
    }

    [TestMethod]
    public void Plan_MissedTopicStudiedLater_IsNotCarriedOver()
    {
        ExistingSession[] existing =
        [
            new(Slot(0), Syntax.Id, IsCompleted: false),
            new(Slot(1), Syntax.Id, IsCompleted: true),
        ];

        AssertTopics([Acts], Plan([Slot(3)], [Acts, Syntax], existing, Monday.AddDays(2)));
    }

    [TestMethod]
    public void Plan_MissedTopicOutsideTheExamNotice_IsIgnored()
    {
        ExistingSession[] existing = [new(Slot(0), Guid.CreateVersion7(), IsCompleted: false)];

        AssertTopics([Acts], Plan([Slot(2)], [Acts], existing, Monday.AddDays(1)));
    }

    [TestMethod]
    public void Plan_MissedReview_IsNotRepeated()
    {
        ExistingSession[] existing = [new(Slot(0), TopicId: null, IsCompleted: false)];

        AssertTopics([Acts, Bids], Plan([Slot(2), Slot(3)], [Acts, Bids], existing, Monday.AddDays(1)));
    }

    [TestMethod]
    public void Plan_SessionsKeptToday_CountForTheDayAndTheReview()
    {
        ExistingSession[] existing = [new(Slot(0, 8), Acts.Id, IsCompleted: false)];

        var sessions = Plan([Slot(0, 9), Slot(1)], [Acts, Bids, Crase], existing);

        Assert.AreEqual(Crase.Id, sessions[0].TopicId);
        Assert.IsNull(sessions[1].TopicId);
    }

    [TestMethod]
    public void Plan_ReviewAlreadyDone_IsNotAddedAgain()
    {
        ExistingSession[] existing =
        [
            new(Slot(0, 8), TopicId: null, IsCompleted: true),
            new(Slot(0, 9), Crase.Id, IsCompleted: true),
        ];

        AssertTopics([Acts], Plan([Slot(1)], [Acts], existing));
    }

    [TestMethod]
    public void Plan_NoTopics_ReturnsNothing()
    {
        Assert.IsEmpty(Plan([Slot(0), Slot(1), Slot(2)], []));
    }

    [TestMethod]
    public void Plan_SharedTopic_AddsUpWhatItIsWorthInEachExam()
    {
        var shared = Topic(Portuguese, Demand(0.2m), Demand(0.25m));

        AssertTopics([shared], Plan([Slot(0)], [Acts, Bids, shared]));
    }

    [TestMethod]
    public void Plan_CloserExam_ComesFirst()
    {
        var soon = Topic(Portuguese, Demand(0.2m, Monday.AddDays(30)));

        AssertTopics([soon], Plan([Slot(0)], [Acts, soon]));
    }

    [TestMethod]
    public void Plan_FromTheLastExamOfATopicOn_LeavesItOut()
    {
        var soon = Topic(Portuguese, Demand(0.9m, Monday.AddDays(1)));

        AssertTopics([Bids, Acts], Plan([Slot(1), Slot(2)], [soon, Acts with { SessionCount = 1 }, Bids]));
        AssertTopics([soon], Plan([Slot(0)], [soon, Acts, Bids]));
    }

    [TestMethod]
    public void Plan_MissedTopicWithoutExamLeft_IsNotCarriedOver()
    {
        var soon = Topic(Portuguese, Demand(0.9m, Monday.AddDays(2)));
        ExistingSession[] existing = [new(Slot(0), soon.Id, IsCompleted: false)];

        AssertTopics([Acts], Plan([Slot(2)], [soon, Acts], existing, Monday.AddDays(1)));
    }

    [TestMethod]
    public void Plan_TopicWithAnotherExamLeft_IsStillPlaced()
    {
        var shared = Topic(Portuguese, Demand(0.1m, Monday.AddDays(1)), Demand(0.5m, Monday.AddDays(90)));

        AssertTopics([shared], Plan([Slot(1)], [shared, Acts]));
    }

    [TestMethod]
    public void Plan_SlotsAfterEveryExam_AreLeftFreeAndTheReviewComesBefore()
    {
        var soon = Topic(Portuguese, Demand(0.6m, Monday.AddDays(3)));
        var sooner = Topic(Law, Demand(0.4m, Monday.AddDays(2)));

        var sessions = Plan([Slot(0), Slot(1), Slot(2), Slot(3), Slot(4)], [soon, sooner]);

        Assert.HasCount(3, sessions);
        Assert.AreEqual(new PlannedSession(Slot(2), TopicId: null), sessions[2]);
    }

    [TestMethod]
    public void Plan_TopicsOfTwoExams_StillAlternateSubjects()
    {
        var soonCrase = Topic(Portuguese, Demand(0.4m, Monday.AddDays(30)));
        var soonSyntax = Topic(Portuguese, Demand(0.3m, Monday.AddDays(30)));

        AssertTopics([soonCrase, Acts], Plan([Slot(0, 8), Slot(0, 9)], [soonCrase, soonSyntax, Acts]));
    }

    private static IReadOnlyList<PlannedSession> Plan(
        IReadOnlyList<StudySlot> slots,
        IReadOnlyList<PlanTopic> topics,
        IReadOnlyList<ExistingSession>? existing = null,
        DateOnly? today = null) => WeekPlanner.Plan(slots, topics, existing ?? [], today ?? Monday);

    private static void AssertTopics(PlanTopic[] expected, IEnumerable<PlannedSession> sessions) =>
        CollectionAssert.AreEqual(
            expected.Select(topic => (Guid?)topic.Id).ToArray(),
            sessions.Select(session => session.TopicId).ToArray());

    private static PlanTopic Topic(Guid subjectId, decimal share) =>
        Topic(subjectId, Demand(share));

    private static PlanTopic Topic(Guid subjectId, params ExamDemand[] demands) =>
        new(Guid.CreateVersion7(), subjectId, demands, Answered: 0, Correct: 0, SessionCount: 0);

    private static ExamDemand Demand(decimal share, DateOnly? examDate = null) =>
        new(examDate, share, StudyPriority.Normal);

    private static StudySlot Slot(int day, int hour = 8) =>
        new(Monday.AddDays(day), new TimeOnly(hour, 0), new TimeOnly(hour, 50));
}
