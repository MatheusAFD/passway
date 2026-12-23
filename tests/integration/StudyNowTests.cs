using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using static Passway.Integration.Tests.StudyScenario;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class StudyNowTests(TestContext testContext)
{
    private ApiFactory _api = null!;
    private StudyScenario _ana = null!;

    private CancellationToken Token => testContext.CancellationToken;

    [TestInitialize]
    public async Task StartAsync()
    {
        _api = await ApiFactory.CreateAsync(Token);
        _ana = await StudyScenario.CreateAsync(_api, Token);
    }

    [TestCleanup]
    public async Task StopAsync() => await _api.DisposeAsync();

    [TestMethod]
    public async Task Now_WithoutExamNotice_OffersChoosingOne()
    {
        var now = await GetNowAsync();

        AssertCase("NoExamNotice", "NoExamNotice", now);
        Assert.IsNull(now.Topic);
        Assert.IsNull(now.SuggestedMinutes);
    }

    [TestMethod]
    public async Task Now_EveryExamHappened_OffersChoosingANotice()
    {
        await _ana.StudyForAsync("court", Monday);
        _ana.MoveTo(Monday.AddDays(1), 8);

        AssertCase("NoExamNotice", "ExamPassed", await GetNowAsync());
    }

    [TestMethod]
    public async Task Now_WithoutRoutine_SuggestsATopicAndWritesNothing()
    {
        await _ana.StudyForAsync("court");

        var now = await GetNowAsync();

        AssertCase("NothingPlanned", "NoRoutine", now);
        Assert.AreEqual(
            new Topic("atos", "Atos administrativos", "Direito Administrativo", "NotPracticed", Answered: 0, Correct: 0),
            now.Topic);
        Assert.AreEqual(
            new Notice("court", "Tribunal", new DateOnly(2027, 6, 14)), Assert.ContainsSingle(now.ExamNotices));
        Assert.AreEqual(40, now.SuggestedMinutes);
        Assert.IsNull(now.Session);
        await using var db = _api.CreateContext();
        Assert.IsFalse(await db.StudyWeeks.AnyAsync(Token));
    }

    [TestMethod]
    public async Task Now_OnTheExamDay_StillSuggestsATopic()
    {
        await _ana.StudyForAsync("court", Monday);

        Assert.IsNotNull((await GetNowAsync()).Topic);
    }

    [TestMethod]
    public async Task Now_RoutineWithoutAPlannedWeek_SaysSo()
    {
        await _ana.StudyForAsync("court");
        await _ana.SetRoutineAsync(("Monday", "19:00:00", "20:30:00"));

        AssertCase("NothingPlanned", "WeekNotPlanned", await GetNowAsync());
    }

    [TestMethod]
    public async Task Now_DayWithoutSessions_SuggestsATopic()
    {
        await _ana.PlanMondayAndWednesdayAsync();
        _ana.MoveTo(Monday.AddDays(1), 8);

        AssertCase("NothingPlanned", "FreeDay", await GetNowAsync());
    }

    [TestMethod]
    [DataRow(8, 0, "PlannedSession", "PlannedLater", 0)]
    [DataRow(19, 20, "PlannedSession", "PlannedNow", 0)]
    [DataRow(19, 50, "PlannedSession", "PlannedLater", 1)]
    [DataRow(20, 30, "EarlierSession", "PlannedEarlier", 0)]
    public async Task Now_PlannedDay_OffersTheSessionThatFitsTheTime(
        int hour, int minute, string expectedCase, string expectedReason, int expectedSession)
    {
        var week = await _ana.PlanMondayAndWednesdayAsync();
        _ana.MoveTo(Monday, hour, minute);

        var now = await GetNowAsync();

        AssertCase(expectedCase, expectedReason, now);
        var expected = week.Sessions[expectedSession];
        Assert.AreEqual((expected.Id, false), (now.Session!.Id, now.Session.IsExtra));
        Assert.AreEqual(expected.TopicSlug, now.Topic!.Slug);
        Assert.AreEqual("court", Assert.ContainsSingle(now.ExamNotices).Slug);
        Assert.AreEqual(expectedSession == 0 ? 50 : 30, now.SuggestedMinutes);
    }

    [TestMethod]
    public async Task Now_Review_HasNoTopic()
    {
        var week = await _ana.PlanMondayAndWednesdayAsync();
        await _ana.CompleteAsync(week.Sessions[0].Id);
        await _ana.CompleteAsync(week.Sessions[1].Id);
        _ana.MoveTo(Monday.AddDays(2), 8);

        var now = await GetNowAsync();

        AssertCase("PlannedSession", "PlannedLater", now);
        Assert.AreEqual("Review", now.Session!.Kind);
        Assert.IsNull(now.Topic);
        Assert.HasCount(1, now.ExamNotices);
    }

    [TestMethod]
    public async Task Now_StartedSession_IsContinuedBeforeThePlannedOne()
    {
        await _ana.PlanMondayAndWednesdayAsync();
        var extra = await _ana.CreateExtraAsync(15, "sintaxe");
        await _ana.StartAsync(extra.Id);
        _ana.MoveTo(Monday, 19, 10);

        var now = await GetNowAsync();

        AssertCase("ContinueSession", "SessionStarted", now);
        Assert.AreEqual((extra.Id, true), (now.Session!.Id, now.Session.IsExtra));
    }

    [TestMethod]
    public async Task Now_ExtraStartedYesterday_IsForgotten()
    {
        await _ana.StudyForAsync("court");
        await _ana.StartAsync((await _ana.CreateExtraAsync(15)).Id);
        _ana.MoveTo(Monday.AddDays(1), 8);

        AssertCase("NothingPlanned", "NoRoutine", await GetNowAsync());
    }

    [TestMethod]
    public async Task Now_StartedSessionAfterTheGoalWasRemoved_IsStillContinued()
    {
        await _ana.StudyForAsync("court");
        await _ana.StartAsync((await _ana.CreateExtraAsync(15)).Id);
        await _ana.StopStudyingAsync("court");

        AssertCase("ContinueSession", "SessionStarted", await GetNowAsync());
    }

    [TestMethod]
    public async Task Now_PlannedSessionOfARemovedGoal_IsNotOffered()
    {
        await _ana.PlanMondayAndWednesdayAsync();
        await _ana.StopStudyingAsync("court");

        AssertCase("NoExamNotice", "NoExamNotice", await GetNowAsync());
    }

    [TestMethod]
    public async Task Now_EverySessionOfTodayDone_IsDoneWithAWayToDoMore()
    {
        var week = await _ana.PlanMondayAndWednesdayAsync();
        await _ana.CompleteAsync(week.Sessions[0].Id);
        await _ana.CompleteAsync(week.Sessions[1].Id);

        var now = await GetNowAsync();

        AssertCase("DoneForToday", "AllDone", now);
        Assert.IsNotNull(now.Topic);
        Assert.AreEqual(40, now.SuggestedMinutes);
    }

    [TestMethod]
    public async Task Now_ExtraFinishedWithoutRoutine_IsDoneForToday()
    {
        await _ana.StudyForAsync("court");
        var session = await _ana.StartAsync((await _ana.CreateExtraAsync(15, "atos")).Id);
        await _ana.AnswerAsync(session.Questions);

        AssertCase("DoneForToday", "AllDone", await GetNowAsync());
    }

    [TestMethod]
    public async Task Now_TopicWithMistakes_ExplainsWithTheNumbers()
    {
        await _ana.PlanMondayAndWednesdayAsync();
        var session = await _ana.StartAsync((await _ana.CreateExtraAsync(15, "atos")).Id);
        await _ana.AnswerAsync(session.Questions[0].Question.Id);
        await _ana.AnswerAsync(session.Questions[1].Question.Id, "E");

        var topic = (await GetNowAsync()).Topic!;

        Assert.AreEqual(("atos", "HasMistakes", 2, 1), (topic.Slug, topic.Reason, topic.Answered, topic.Correct));
    }

    [TestMethod]
    public async Task Now_RunningMockExam_ComesFirstUntilItsTimeEnds()
    {
        await _ana.PlanMondayAndWednesdayAsync();
        var started = await _ana.Client.PostAsJsonAsync(
            "/api/mock-exams", new { kind = "ShortExam", examNoticeSlug = "agency", questionCount = 2 }, Token);
        Assert.IsFalse(started.IsSuccessStatusCode);
        await _ana.StudyForAsync("agency");
        started = await _ana.Client.PostAsJsonAsync(
            "/api/mock-exams", new { kind = "ShortExam", examNoticeSlug = "agency", questionCount = 2 }, Token);
        started.EnsureSuccessStatusCode();

        var now = await GetNowAsync();

        AssertCase("ContinueMockExam", "MockExamRunning", now);
        Assert.AreEqual("Agência", now.MockExam!.ExamNoticeName);
        Assert.IsGreaterThan(_api.Clock.Now, now.MockExam.EndsAt);
        Assert.IsNull(now.Session);

        _ana.MoveTo(Monday, 18);
        AssertCase("PlannedSession", "PlannedLater", await GetNowAsync());
    }

    private static void AssertCase(string expectedCase, string expectedReason, Now now) =>
        Assert.AreEqual((expectedCase, expectedReason), (now.Case, now.Reason));

    private async Task<Now> GetNowAsync() =>
        (await _ana.Client.GetFromJsonAsync<Now>("/api/study-plan/now", Token))!;

    private sealed record MockExam(Guid Id, string ExamNoticeName, DateTimeOffset EndsAt);

    private sealed record OfferedSession(Guid Id, string Kind, bool IsExtra);

    private sealed record Topic(
        string Slug, string Name, string SubjectName, string Reason, int Answered, int Correct);

    private sealed record Notice(string Slug, string Name, DateOnly? ExamDate);

    private sealed record Now(
        string Case,
        string Reason,
        MockExam? MockExam,
        OfferedSession? Session,
        Topic? Topic,
        Notice[] ExamNotices,
        int? SuggestedMinutes);
}
