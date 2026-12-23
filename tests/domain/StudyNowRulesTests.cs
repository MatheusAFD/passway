using Passway.Domain.StudyPlans;

namespace Passway.Domain.Tests;

[TestClass]
public sealed class StudyNowRulesTests
{
    private static readonly DateOnly Today = new(2027, 3, 1);
    private static readonly DateTime Now = Today.ToDateTime(new TimeOnly(19, 30));
    private static readonly DaySession Running = Session(19);
    private static readonly DaySession Later = Session(21);
    private static readonly DaySession Earlier = Session(8);

    [TestMethod]
    public void FindSession_StartedToday_ComesBeforeThePlannedOnes()
    {
        var started = Earlier with { StartedAt = Now.AddHours(-2) };
        var startedLast = Session(9) with { StartedAt = Now.AddHours(-1), IsExtra = true };

        AssertFound(startedLast, StudyNowCase.ContinueSession, StudyNowReason.SessionStarted, started, Running, startedLast);
    }

    [TestMethod]
    public void FindSession_StartedOnAnotherDay_IsNotContinued()
    {
        var yesterday = new DaySession(
            Guid.NewGuid(),
            new StudySlot(Today.AddDays(-1), new TimeOnly(19, 0), new TimeOnly(19, 50)),
            StartedAt: Now.AddDays(-1),
            IsExtra: false,
            IsCompleted: false);

        Assert.IsNull(StudyNowRules.FindSession([yesterday], Now));
    }

    [TestMethod]
    public void FindSession_SlotOfNow_ComesBeforeTheNextOnes()
    {
        AssertFound(Running, StudyNowCase.PlannedSession, StudyNowReason.PlannedNow, Later, Earlier, Running);
    }

    [TestMethod]
    public void FindSession_SlotLaterToday_ComesBeforeTheOneThatPassed()
    {
        AssertFound(Later, StudyNowCase.PlannedSession, StudyNowReason.PlannedLater, Earlier, Later);
    }

    [TestMethod]
    public void FindSession_OnlyPassedSlots_OffersTheFirst()
    {
        AssertFound(Earlier, StudyNowCase.EarlierSession, StudyNowReason.PlannedEarlier, Session(10), Earlier);
    }

    [TestMethod]
    public void FindSession_CompletedOrNeverStartedExtra_IsNotOffered()
    {
        DaySession[] sessions =
        [
            Running with { StartedAt = Now, IsCompleted = true },
            Running with { IsExtra = true },
            Earlier with { IsExtra = true },
        ];

        Assert.IsNull(StudyNowRules.FindSession(sessions, Now));
    }

    [TestMethod]
    public void IsDoneForToday_NeedsACompletedSessionOfToday()
    {
        var done = Earlier with { IsCompleted = true };
        var doneAhead = done with { Slot = done.Slot with { Date = Today.AddDays(1) } };

        Assert.IsTrue(StudyNowRules.IsDoneForToday([done], Today));
        Assert.IsTrue(StudyNowRules.IsDoneForToday([done with { IsExtra = true }], Today));
        Assert.IsFalse(StudyNowRules.IsDoneForToday([doneAhead], Today));
        Assert.IsFalse(StudyNowRules.IsDoneForToday([Earlier with { IsExtra = true }], Today));
    }

    private static DaySession Session(int hour) => new(
        Guid.NewGuid(),
        new StudySlot(Today, new TimeOnly(hour, 0), new TimeOnly(hour, 50)),
        StartedAt: null,
        IsExtra: false,
        IsCompleted: false);

    private static void AssertFound(
        DaySession expected, StudyNowCase expectedCase, StudyNowReason expectedReason, params DaySession[] sessions)
    {
        Assert.AreEqual(
            new NextSession(expected.Id, expectedCase, expectedReason),
            StudyNowRules.FindSession(sessions, Now));
    }
}
