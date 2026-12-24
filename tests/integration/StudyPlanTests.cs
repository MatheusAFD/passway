using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Passway.Domain.Exams;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class StudyPlanTests(TestContext testContext)
{
    private const string RoutineUrl = "/api/study-plan/routine";
    private const string WeekUrl = "/api/study-plan/week";

    private static readonly TimeSpan SaoPauloOffset = TimeSpan.FromHours(-3);
    private static readonly DateOnly Monday = new(2027, 3, 1);
    private static readonly DateOnly Tuesday = Monday.AddDays(1);
    private static readonly DateOnly Wednesday = Monday.AddDays(2);
    private static readonly Time[] MondayAndWednesday =
        [new("Monday", "19:00:00", "20:30:00"), new("Wednesday", "19:00:00", "19:50:00")];

    private static readonly Time[] WeekNights =
    [
        new("Monday", "19:00:00", "19:50:00"),
        new("Tuesday", "19:00:00", "19:50:00"),
        new("Wednesday", "19:00:00", "19:50:00"),
        new("Thursday", "19:00:00", "19:50:00"),
        new("Friday", "19:00:00", "19:50:00"),
    ];

    private static readonly ExamFile Exam = new(
        "exam",
        "Cebraspe",
        "STM",
        "Técnico",
        2026,
        "https://example.com/p.pdf",
        [],
        [Question(1, "atos"), Question(2, "atos"), Question(3, "atos")]);

    private ApiFactory _api = null!;
    private HttpClient _client = null!;

    private CancellationToken Token => testContext.CancellationToken;

    [TestInitialize]
    public async Task StartAsync()
    {
        _api = await ApiFactory.CreateAsync(Token);
        MoveTo(Monday, 8);
        await SampleData.LoadAsync(_api, Token, Exam);
        _client = await SignInAsync("ana@example.com");
    }

    [TestCleanup]
    public async Task StopAsync() => await _api.DisposeAsync();

    [TestMethod]
    [DataRow("GET", RoutineUrl)]
    [DataRow("PUT", RoutineUrl)]
    [DataRow("PUT", WeekUrl)]
    [DataRow("PUT", "/api/study-plan/sessions/0195a000-0000-7000-8000-000000000000/completion")]
    [DataRow("DELETE", "/api/study-plan/sessions/0195a000-0000-7000-8000-000000000000/completion")]
    public async Task AnyRoute_WithoutLogin_Returns401(string method, string url)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), url)
        {
            Content = JsonContent.Create(new Routine([], [])),
        };

        var response = await _api.CreateBrowser().SendAsync(request, Token);

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    public async Task Preflight_DeleteFromTheWebApp_IsAllowed()
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Options, $"/api/study-plan/sessions/{Guid.CreateVersion7()}/completion");
        request.Headers.Add("Origin", ApiFactory.WebOrigin);
        request.Headers.Add("Access-Control-Request-Method", "DELETE");

        var response = await _api.CreateBrowser().SendAsync(request, Token);

        Assert.Contains("DELETE", string.Join(',', response.Headers.GetValues("Access-Control-Allow-Methods")));
    }

    [TestMethod]
    public async Task Preflight_IdempotencyKeyFromTheWebApp_IsAllowed()
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, IdempotentRequests.AnswersUrl);
        request.Headers.Add("Origin", ApiFactory.WebOrigin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "idempotency-key");

        var response = await _api.CreateBrowser().SendAsync(request, Token);

        Assert.Contains(
            "Idempotency-Key", string.Join(',', response.Headers.GetValues("Access-Control-Allow-Headers")));
    }

    [TestMethod]
    public async Task Routine_Saved_IsReturnedInOrderWithoutPastRestrictions()
    {
        await SetRoutineAsync(
            [new("Sunday", "09:00:00", "10:00:00"), new("Monday", "20:00:00", "21:00:00"), new("Monday", "08:00:00", "09:00:00")],
            [
                new("Thursday", Date: null, "14:00:00", "16:00:00"),
                new(DayOfWeek: null, Monday.AddDays(-1), StartsAt: null, EndsAt: null),
                new(DayOfWeek: null, Monday, StartsAt: null, EndsAt: null),
            ]);

        var routine = await _client.GetFromJsonAsync<Routine>(RoutineUrl, Token);

        CollectionAssert.AreEqual(
            new Time[]
            {
                new("Monday", "08:00:00", "09:00:00"),
                new("Monday", "20:00:00", "21:00:00"),
                new("Sunday", "09:00:00", "10:00:00"),
            },
            routine!.Availability);
        CollectionAssert.AreEquivalent(
            new Restriction[]
            {
                new("Thursday", Date: null, "14:00:00", "16:00:00"),
                new(DayOfWeek: null, Monday, StartsAt: null, EndsAt: null),
            },
            routine.Restrictions);
    }

    [TestMethod]
    public async Task Routine_SavedTwice_ReplacesTheFirst()
    {
        await SetRoutineAsync(MondayAndWednesday);
        await SetRoutineAsync([MondayAndWednesday[1]]);

        var routine = await _client.GetFromJsonAsync<Routine>(RoutineUrl, Token);

        Assert.HasCount(1, routine!.Availability);
    }

    [TestMethod]
    public async Task Routine_Invalid_Returns400AndKeepsTheSavedOne()
    {
        await SetRoutineAsync(MondayAndWednesday);

        var response = await _client.PutAsJsonAsync(
            RoutineUrl, new Routine([new("Monday", "20:00:00", "19:00:00")], []), Token);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("O fim precisa ser depois do início.", await response.Content.ReadAsStringAsync(Token));
        Assert.HasCount(2, (await _client.GetFromJsonAsync<Routine>(RoutineUrl, Token))!.Availability);
    }

    [TestMethod]
    [DataRow(99)]
    [DataRow("Segunda")]
    public async Task Routine_UnknownWeekDay_Returns400(object dayOfWeek)
    {
        var routine = new
        {
            availability = new[] { new { dayOfWeek, startsAt = "19:00:00", endsAt = "20:00:00" } },
            restrictions = Array.Empty<Restriction>(),
        };

        var response = await _client.PutAsJsonAsync(RoutineUrl, routine, Token);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task Week_WithoutExamNotice_Returns409()
    {
        await SetRoutineAsync(MondayAndWednesday);

        await AssertRefusedAsync("NoExamNotice", "Escolha um edital");
    }

    [TestMethod]
    public async Task Week_WithoutExamDate_IsPlannedWithoutForecast()
    {
        await SetRoutineAsync(MondayAndWednesday);
        await SetGoalAsync("agency");

        var week = await GetWeekAsync();

        Assert.AreEqual("03-01 19:00 crase, 03-03 19:00 Review", Describe(week));
        Assert.IsNull(week.ExamDate);
        Assert.IsNull(week.Forecast);
        Assert.AreEqual(
            new WeekNotice("agency", "Agência", ExamDate: null, Forecast: null),
            Assert.ContainsSingle(week.ExamNotices));
        CollectionAssert.AreEqual(Ids(week), Ids(await GetWeekAsync()));
    }

    [TestMethod]
    public async Task Week_ExamAlreadyHappened_Returns409()
    {
        await SetRoutineAsync(MondayAndWednesday);
        await SetGoalAsync("court", Tuesday);
        MoveTo(Wednesday, 8);

        await AssertRefusedAsync("ExamPassed", "data da prova");
    }

    [TestMethod]
    public async Task Week_WithoutAvailability_Returns409()
    {
        await SetGoalAsync("court");

        await AssertRefusedAsync("NoRoutine", "horário livre");
    }

    [TestMethod]
    public async Task Week_FirstTime_PlansFromNowOn()
    {
        await PrepareAsync();

        var week = await GetWeekAsync();

        Assert.AreEqual(Monday, week.StartsOn);
        Assert.AreEqual(Monday.AddDays(6), week.EndsOn);
        Assert.AreEqual(Monday, week.Today);
        Assert.AreEqual(new DateOnly(2027, 6, 14), week.ExamDate);
        Assert.IsNull(week.MissedOn);
        Assert.AreEqual("03-01 19:00 atos, 03-01 20:00 crase, 03-03 19:00 Review", Describe(week));
        var first = week.Sessions[0];
        Assert.AreEqual("Atos administrativos", first.TopicName);
        Assert.AreEqual("Direito Administrativo", first.SubjectName);
        Assert.AreEqual((44, 3, "New"), (first.ReadingMinutes, first.QuestionCount, first.PracticeMode));
        Assert.AreEqual((30, 0, null), (week.Sessions[1].ReadingMinutes, week.Sessions[1].QuestionCount, week.Sessions[1].PracticeMode));
        Assert.IsNull(week.Sessions[2].PracticeMode);
    }

    [TestMethod]
    [DataRow(7, 140, 2, 0.875)]
    [DataRow(8, 230, 3, 1)]
    public async Task Week_Forecast_AddsUpTimeAndTopicsUntilTheExam(
        int daysUntilExam, int freeMinutes, int coveredTopics, double coveredShare)
    {
        await PrepareAsync(Monday.AddDays(daysUntilExam));

        var forecast = (await GetWeekAsync()).Forecast!;

        Assert.AreEqual(new Forecast(freeMinutes, coveredTopics, TotalTopics: 3, (decimal)coveredShare), forecast);
    }

    [TestMethod]
    public async Task Week_LongPreparation_CoversEveryTopic()
    {
        await PrepareAsync();

        var forecast = (await GetWeekAsync()).Forecast!;

        Assert.AreEqual((3, 3, 1m), (forecast.CoveredTopics, forecast.TotalTopics, forecast.CoveredShare));
    }

    [TestMethod]
    public async Task Week_RepeatedAfterAnswering_StaysTheSame()
    {
        await PrepareAsync();
        var before = await GetWeekAsync();
        await AnswerAsync("C");
        await AnswerAsync("E");
        await AnswerAsync("C");
        MoveTo(Monday, 21);

        var after = await GetWeekAsync();

        CollectionAssert.AreEqual(Ids(before), Ids(after));
        Assert.AreEqual("Wrong", after.Sessions[0].PracticeMode);
        Assert.AreEqual("Wrong", after.Sessions[2].PracticeMode);
        Assert.AreEqual(3, after.Sessions[0].QuestionCount);
    }

    [TestMethod]
    public async Task Week_RequestedTwiceAtOnce_IsPlannedOnce()
    {
        await PrepareAsync();

        var weeks = await Task.WhenAll(GetWeekAsync(), GetWeekAsync(), GetWeekAsync());

        CollectionAssert.AreEqual(Ids(weeks[0]), Ids(weeks[1]));
        CollectionAssert.AreEqual(Ids(weeks[0]), Ids(weeks[2]));
        await using var db = _api.CreateContext();
        Assert.AreEqual(3, await db.StudySessions.CountAsync(Token));
    }

    [TestMethod]
    public async Task Week_MissedDay_MovesTheTopicWithoutAddingTime()
    {
        await PrepareAsync();
        await GetWeekAsync();
        MoveTo(Tuesday, 8);

        var week = await GetWeekAsync();

        Assert.AreEqual(Monday, week.MissedOn);
        Assert.AreEqual("03-01 19:00 atos, 03-01 20:00 crase, 03-03 19:00 atos", Describe(week));
        CollectionAssert.AreEqual(Ids(week), Ids(await GetWeekAsync()));
    }

    [TestMethod]
    public async Task Week_AfterTheDayItWasReorganized_StopsMentioningTheMissedDay()
    {
        await PrepareAsync();
        await GetWeekAsync();
        MoveTo(Tuesday, 8);
        await GetWeekAsync();
        MoveTo(Wednesday, 8);

        Assert.IsNull((await GetWeekAsync()).MissedOn);
    }

    [TestMethod]
    public async Task Week_CompletedDay_IsNotMissed()
    {
        await PrepareAsync();
        var week = await GetWeekAsync();
        await CompleteAsync(week.Sessions[0].Id);
        await CompleteAsync(week.Sessions[1].Id);
        MoveTo(Tuesday, 8);

        var next = await GetWeekAsync();

        Assert.IsNull(next.MissedOn);
        CollectionAssert.AreEqual(Ids(week), Ids(next));
    }

    [TestMethod]
    public async Task Week_NextMonday_StartsClean()
    {
        await PrepareAsync();
        await GetWeekAsync();
        MoveTo(Monday.AddDays(7), 8);

        var week = await GetWeekAsync();

        Assert.AreEqual(Monday.AddDays(7), week.StartsOn);
        Assert.IsNull(week.MissedOn);
        Assert.HasCount(3, week.Sessions);
        Assert.IsTrue(week.Sessions.All(session => session.Date >= Monday.AddDays(7)));
    }

    [TestMethod]
    public async Task Week_SundayNightInSaoPaulo_IsStillTheSameWeek()
    {
        await PrepareAsync();
        MoveTo(Monday.AddDays(6), 23);

        Assert.AreEqual(Monday, (await GetWeekAsync()).StartsOn);
    }

    [TestMethod]
    public async Task Week_RoutineChanged_KeepsCompletedAndStartedSessions()
    {
        await PrepareAsync();
        var before = await GetWeekAsync();
        await CompleteAsync(before.Sessions[0].Id);
        MoveTo(Monday, 20, 10);
        await SetRoutineAsync([new("Friday", "08:00:00", "08:50:00"), new("Saturday", "08:00:00", "08:50:00")]);

        var after = await GetWeekAsync();

        Assert.AreEqual("03-01 19:00 atos, 03-01 20:00 crase, 03-05 08:00 atos, 03-06 08:00 Review", Describe(after));
        CollectionAssert.AreEqual(Ids(before)[..2], Ids(after)[..2]);
        Assert.IsTrue(after.Sessions[0].IsCompleted);
    }

    [TestMethod]
    public async Task Week_RestrictionAdded_FreesThatTime()
    {
        await PrepareAsync();
        await GetWeekAsync();
        await SetRoutineAsync(MondayAndWednesday, [new("Monday", Date: null, "18:00:00", "20:00:00")]);

        var week = await GetWeekAsync();

        Assert.AreEqual("03-01 20:00 atos, 03-03 19:00 atos", Describe(week));
    }

    [TestMethod]
    public async Task Week_NoTimeLeftByRestrictions_IsEmpty()
    {
        await PrepareAsync();
        await SetRoutineAsync(
            MondayAndWednesday,
            [
                new("Monday", Date: null, StartsAt: null, EndsAt: null),
                new("Wednesday", Date: null, StartsAt: null, EndsAt: null),
            ]);

        var week = await GetWeekAsync();

        Assert.IsEmpty(week.Sessions);
        Assert.AreEqual(new Forecast(FreeMinutes: 0, CoveredTopics: 0, TotalTopics: 3, CoveredShare: 0m), week.Forecast);
    }

    [TestMethod]
    public async Task Week_ExamNoticeChanged_ReplansOnlyTheFuture()
    {
        await PrepareAsync();
        var before = await GetWeekAsync();
        await CompleteAsync(before.Sessions[0].Id);
        await SetGoalAsync("agency", new DateOnly(2027, 6, 1));

        var after = await GetWeekAsync();

        Assert.AreEqual("03-01 19:00 atos, 03-01 20:00 crase, 03-03 19:00 Review", Describe(after));
        Assert.AreEqual(before.Sessions[0].Id, after.Sessions[0].Id);
        Assert.AreEqual("Atos administrativos", after.Sessions[0].TopicName);
        Assert.IsNull(after.Sessions[0].PracticeMode);
        Assert.AreEqual((1, 1), (after.Forecast!.CoveredTopics, after.Forecast.TotalTopics));
    }

    [TestMethod]
    public async Task Week_OneGoal_NamesItsNoticeInTheWeekAndInEachTopic()
    {
        await PrepareAsync();

        var week = await GetWeekAsync();

        Assert.AreEqual(
            new WeekNotice("court", "Tribunal", new DateOnly(2027, 6, 14), week.Forecast),
            Assert.ContainsSingle(week.ExamNotices));
        CollectionAssert.AreEqual(
            new[] { "court", "court", "court" },
            week.Sessions.Select(session => string.Join(' ', session.ExamNoticeSlugs)).ToArray());
    }

    [TestMethod]
    public async Task Week_TwoGoals_HasTheDateAndForecastOfEach()
    {
        await PrepareAsync();
        await SaveGoalAsync("agency", Monday.AddDays(8));

        var week = await GetWeekAsync();

        Assert.AreEqual(Monday.AddDays(8), week.ExamDate);
        Assert.AreEqual(week.Forecast, week.ExamNotices[0].Forecast);
        CollectionAssert.AreEqual(
            new (string, DateOnly?, int)[] { ("agency", Monday.AddDays(8), 1), ("court", new DateOnly(2027, 6, 14), 3) },
            week.ExamNotices
                .Select(notice => (notice.Slug, notice.ExamDate, notice.Forecast!.TotalTopics))
                .ToArray());
        CollectionAssert.AreEqual(
            new[] { "agency", "court" },
            week.Sessions.First(session => session.TopicSlug == "crase").ExamNoticeSlugs);
    }

    [TestMethod]
    public async Task Week_TwoGoals_StudiesASharedTopicOnceForBoth()
    {
        await PrepareAsync();
        await SaveGoalAsync("agency", Monday.AddDays(8));

        Assert.AreEqual(
            "03-01 19:00 crase [agency court], 03-01 20:00 atos [court], 03-03 19:00 Review [agency court]",
            DescribeWithNotices(await GetWeekAsync()));
    }

    [TestMethod]
    [DataRow("Normal", "crase")]
    [DataRow("High", "atos")]
    public async Task Week_HighGoal_WeighsMore(string courtPriority, string firstTopic)
    {
        await PrepareAsync();
        await SaveGoalAsync("agency", examDate: null);
        await SaveGoalAsync("court", examDate: null, courtPriority);

        Assert.AreEqual(firstTopic, (await GetWeekAsync()).Sessions[0].TopicSlug);
    }

    [TestMethod]
    public async Task Week_ExamInTheMiddle_BlocksThatDayAndGoesOnWithTheOther()
    {
        await PrepareCourtOnWednesdayAsync();

        Assert.AreEqual(
            "03-01 19:00 atos [court], 03-02 19:00 crase [court agency], "
                + "03-04 19:00 crase [agency], 03-05 19:00 Review [agency]",
            DescribeWithNotices(await GetWeekAsync()));
    }

    [TestMethod]
    public async Task Week_ExamHappened_KeepsTheWeekAsItWasPlanned()
    {
        await PrepareCourtOnWednesdayAsync();
        var before = await GetWeekAsync();
        await CompleteAsync(before.Sessions[0].Id);
        await CompleteAsync(before.Sessions[1].Id);
        var plannedAt = await GetPlannedAtAsync();
        MoveTo(Wednesday.AddDays(1), 8);

        var after = await GetWeekAsync();

        Assert.AreEqual(plannedAt, await GetPlannedAtAsync());
        Assert.AreEqual(DescribeWithNotices(before), DescribeWithNotices(after));
        CollectionAssert.AreEqual(Ids(before), Ids(after));
        Assert.AreEqual(3, before.Sessions[0].QuestionCount);
        Assert.AreEqual(3, after.Sessions[0].QuestionCount);
        Assert.AreEqual("agency", Assert.ContainsSingle(after.ExamNotices).Slug);
    }

    [TestMethod]
    public async Task Week_PlannedAgainAfterAnExam_StillNamesItInWhatWasStudied()
    {
        await PrepareCourtOnWednesdayAsync();
        var before = await GetWeekAsync();
        await CompleteAsync(before.Sessions[0].Id);
        var plannedAt = await GetPlannedAtAsync();
        MoveTo(Wednesday.AddDays(1), 8);

        var after = await GetWeekAsync();

        Assert.AreNotEqual(plannedAt, await GetPlannedAtAsync());
        Assert.AreEqual(before.Sessions[0].Id, after.Sessions[0].Id);
        Assert.AreEqual(DescribeWithNotices(before), DescribeWithNotices(after));
        CollectionAssert.AreEqual(Ids(after), Ids(await GetWeekAsync()));
    }

    [TestMethod]
    public async Task Week_GoalOfAPastExamRemoved_StaysTheSameAndReadableByTheAssistant()
    {
        await PrepareCourtOnWednesdayAsync();
        var before = await GetWeekAsync();
        await CompleteAsync(before.Sessions[0].Id);
        await CompleteAsync(before.Sessions[1].Id);
        MoveTo(Wednesday.AddDays(1), 8);
        await RemoveGoalAsync("court");

        var after = await GetWeekAsync();

        CollectionAssert.AreEqual(Ids(before), Ids(after));
        Assert.AreEqual(
            "03-01 19:00 atos [], 03-02 19:00 crase [agency], 03-04 19:00 crase [agency], 03-05 19:00 Review [agency]",
            DescribeWithNotices(after));
        Assert.AreEqual(4, await CountSessionsSeenByTheAssistantAsync());
    }

    [TestMethod]
    public async Task Week_GoalAdded_ReplansOnlyTheFuture()
    {
        await SetGoalAsync("court", Monday.AddDays(60));
        await SetRoutineAsync(WeekNights);
        var before = await GetWeekAsync();
        await CompleteAsync(before.Sessions[0].Id);
        MoveTo(Tuesday, 19, 10);
        await SaveGoalAsync("agency", Monday.AddDays(20));

        var after = await GetWeekAsync();

        CollectionAssert.AreEqual(Ids(before)[..2], Ids(after)[..2]);
        Assert.IsTrue(after.Sessions[0].IsCompleted);
        Assert.IsEmpty(Ids(before)[2..].Intersect(Ids(after)));
        Assert.Contains("agency", after.Sessions[2].ExamNoticeSlugs);
    }

    [TestMethod]
    public async Task Week_GoalRemoved_DropsItsTopicsFromTheFuture()
    {
        await PrepareAsync();
        await SaveGoalAsync("agency", Monday.AddDays(8));
        await SetRoutineAsync(WeekNights);
        await CompleteAsync((await GetWeekAsync()).Sessions[0].Id);
        await RemoveGoalAsync("court");

        var week = await GetWeekAsync();

        Assert.IsTrue(week.Sessions[0].IsCompleted);
        Assert.IsTrue(week.Sessions.Skip(1).All(session => session.TopicSlug is "crase" or null));
        Assert.IsTrue(week.Sessions.All(session => session.ExamNoticeSlugs is ["agency"]));
    }

    [TestMethod]
    public async Task Week_OfficialDateChanged_IsPlannedAgain()
    {
        await PrepareAsync();
        await GetWeekAsync();
        await using (var db = _api.CreateContext())
        {
            await db.ExamNotices
                .Where(notice => notice.Slug == "court")
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(notice => notice.ExamDate, (DateOnly?)Wednesday),
                    Token);
        }

        var week = await GetWeekAsync();

        Assert.AreEqual("03-01 19:00 atos, 03-01 20:00 crase", Describe(week));
        Assert.AreEqual(Wednesday, week.ExamDate);
    }

    [TestMethod]
    public async Task Week_Forecasts_ShareTheHoursAndStopAtEachExam()
    {
        await SetGoalAsync("court", Monday.AddDays(7));
        await SaveGoalAsync("agency", Monday.AddDays(60));
        await SetRoutineAsync([MondayAndWednesday[1]]);

        var week = await GetWeekAsync();

        Assert.AreEqual("03-03 19:00 atos", Describe(week));
        Assert.AreEqual(new Forecast(50, CoveredTopics: 1, TotalTopics: 3, 0.75m), week.ExamNotices[0].Forecast);
        Assert.AreEqual(new Forecast(450, CoveredTopics: 1, TotalTopics: 1, 1m), week.ExamNotices[1].Forecast);
    }

    [TestMethod]
    public async Task Week_TopicStudiedAfterTheFirstExam_CountsOnlyForTheOther()
    {
        await SetGoalAsync("court", Tuesday);
        await SaveGoalAsync("agency", Monday.AddDays(8));
        await SetRoutineAsync([MondayAndWednesday[1]]);

        var week = await GetWeekAsync();

        Assert.AreEqual("03-03 19:00 crase [agency]", DescribeWithNotices(week));
        Assert.AreEqual(new Forecast(0, CoveredTopics: 0, TotalTopics: 3, 0m), week.ExamNotices[0].Forecast);
        Assert.AreEqual(new Forecast(50, CoveredTopics: 1, TotalTopics: 1, 1m), week.ExamNotices[1].Forecast);
    }

    [TestMethod]
    public async Task Week_TwoGoalsUnchanged_IsNotPlannedAgain()
    {
        await PrepareAsync();
        await SaveGoalAsync("agency", Monday.AddDays(8));
        await GetWeekAsync();
        var plannedAt = await GetPlannedAtAsync();
        MoveTo(Monday, 9);

        await GetWeekAsync();

        Assert.AreEqual(plannedAt, await GetPlannedAtAsync());
    }

    [TestMethod]
    [DataRow("agency", "2027-05-02", "Normal")]
    [DataRow("court", null, "High")]
    [DataRow("court", "2027-05-02", "Normal")]
    public async Task Week_GoalAddedOrChanged_IsPlannedAgain(string slug, string? examDate, string priority)
    {
        await PrepareAsync();
        await GetWeekAsync();
        var plannedAt = await GetPlannedAtAsync();
        await SaveGoalAsync(slug, examDate is null ? null : DateOnly.Parse(examDate, null), priority);
        MoveTo(Monday, 9);

        await GetWeekAsync();

        Assert.AreNotEqual(plannedAt, await GetPlannedAtAsync());
    }

    [TestMethod]
    public async Task Week_GoalWithoutDateAdded_JoinsThePlanWithoutForecast()
    {
        await PrepareAsync();
        await GetWeekAsync();
        var plannedAt = await GetPlannedAtAsync();
        await SaveGoalAsync("agency", examDate: null);
        MoveTo(Monday, 9);

        var week = await GetWeekAsync();

        CollectionAssert.AreEqual(
            new[] { "court", "agency" },
            week.ExamNotices.Select(notice => notice.Slug).ToArray());
        Assert.IsNotNull(week.ExamNotices[0].Forecast);
        Assert.IsNull(week.ExamNotices[1].Forecast);
        Assert.AreNotEqual(plannedAt, await GetPlannedAtAsync());
    }

    [TestMethod]
    public async Task Week_FirstExamHappened_GoesOnWithTheOther()
    {
        await PrepareAsync();
        await SaveGoalAsync("agency", Monday);
        await GetWeekAsync();
        MoveTo(Tuesday, 8);

        var week = await GetWeekAsync();

        Assert.AreEqual("court", Assert.ContainsSingle(week.ExamNotices).Slug);
        Assert.AreEqual(new DateOnly(2027, 6, 14), week.ExamDate);
    }

    [TestMethod]
    public async Task Week_GoalRemoved_KeepsCompletedSessions()
    {
        await PrepareAsync();
        await SaveGoalAsync("agency", Monday.AddDays(8));
        var completedId = (await GetWeekAsync()).Sessions[0].Id;
        await CompleteAsync(completedId);
        await RemoveGoalAsync("agency");

        var week = await GetWeekAsync();

        Assert.AreEqual("court", Assert.ContainsSingle(week.ExamNotices).Slug);
        Assert.IsTrue(week.Sessions.Single(session => session.Id == completedId).IsCompleted);
    }

    [TestMethod]
    public async Task Week_ExamDateBroughtForward_DropsSessionsFromThatDayOn()
    {
        await PrepareAsync();
        await GetWeekAsync();
        await SetGoalAsync("court", Wednesday);

        Assert.AreEqual("03-01 19:00 atos, 03-01 20:00 crase", Describe(await GetWeekAsync()));
    }

    [TestMethod]
    public async Task Week_OnTheExamDay_HasNoSession()
    {
        await PrepareAsync(Monday);

        var week = await GetWeekAsync();

        Assert.IsEmpty(week.Sessions);
        Assert.AreEqual(0, week.Forecast!.FreeMinutes);
    }

    [TestMethod]
    public async Task Completion_CanBeUndone()
    {
        await PrepareAsync();
        var id = (await GetWeekAsync()).Sessions[0].Id;

        Assert.AreEqual(HttpStatusCode.NoContent, await CompleteAsync(id));
        Assert.AreEqual(HttpStatusCode.NoContent, await CompleteAsync(id));
        Assert.IsTrue((await GetWeekAsync()).Sessions[0].IsCompleted);

        Assert.AreEqual(HttpStatusCode.NoContent, await UndoAsync(id));
        Assert.IsFalse((await GetWeekAsync()).Sessions[0].IsCompleted);
    }

    [TestMethod]
    public async Task Completion_OfAPastDayInTheSameWeek_IsAccepted()
    {
        await PrepareAsync();
        var id = (await GetWeekAsync()).Sessions[0].Id;
        MoveTo(Tuesday, 8);
        await GetWeekAsync();

        Assert.AreEqual(HttpStatusCode.NoContent, await CompleteAsync(id));
        Assert.IsTrue((await GetWeekAsync()).Sessions[0].IsCompleted);
    }

    [TestMethod]
    public async Task Completion_OfAnotherWeek_Returns404()
    {
        await PrepareAsync();
        var id = (await GetWeekAsync()).Sessions[0].Id;
        MoveTo(Monday.AddDays(7), 8);

        Assert.AreEqual(HttpStatusCode.NotFound, await CompleteAsync(id));
        Assert.AreEqual(HttpStatusCode.NotFound, await UndoAsync(id));
    }

    [TestMethod]
    public async Task Plan_OfOnePerson_IsInvisibleToAnother()
    {
        await PrepareAsync();
        var id = (await GetWeekAsync()).Sessions[0].Id;
        _client = await SignInAsync("bia@example.com");

        Assert.AreEqual(HttpStatusCode.NotFound, await CompleteAsync(id));
        Assert.AreEqual(HttpStatusCode.NotFound, await UndoAsync(id));
        Assert.IsEmpty((await _client.GetFromJsonAsync<Routine>(RoutineUrl, Token))!.Availability);
        await using var db = _api.CreateContext();
        Assert.IsFalse(await db.StudySessions.AnyAsync(session => session.CompletedAt != null, Token));
    }

    private static QuestionFile Question(int number, string topic) =>
        new(
            number,
            QuestionType.TrueFalse,
            Command: "Julgue.",
            Statement: $"Item {number}",
            Options: [],
            Answer: "C",
            IsVoided: false,
            Passage: null,
            topic,
            UnusableReason: null);

    private static string Describe(Week week) => string.Join(
        ", ", week.Sessions.Select(session => $"{session.Date:MM-dd} {session.StartsAt[..5]} {session.TopicSlug ?? session.Kind}"));

    private static string DescribeWithNotices(Week week) => string.Join(
        ", ",
        week.Sessions.Select(session =>
            $"{session.Date:MM-dd} {session.StartsAt[..5]} {session.TopicSlug ?? session.Kind} [{string.Join(' ', session.ExamNoticeSlugs)}]"));

    private static Guid[] Ids(Week week) => [.. week.Sessions.Select(session => session.Id)];

    private void MoveTo(DateOnly date, int hour, int minute = 0) =>
        _api.Clock.Now =
            new DateTimeOffset(date.ToDateTime(new TimeOnly(hour, minute)), SaoPauloOffset).ToUniversalTime();

    private Task<HttpClient> SignInAsync(string email) => _api.CreateSignedInClientAsync(email, Token);

    private async Task PrepareAsync(DateOnly? examDate = null)
    {
        await SetGoalAsync("court", examDate);
        await SetRoutineAsync(MondayAndWednesday);
    }

    private async Task PrepareCourtOnWednesdayAsync()
    {
        await SetGoalAsync("court", Wednesday);
        await SaveGoalAsync("agency", examDate: null);
        await SetRoutineAsync(WeekNights);
    }

    private async Task RemoveGoalAsync(string slug) =>
        (await _client.DeleteAsync($"/api/study-goals/{slug}", Token)).EnsureSuccessStatusCode();

    private async Task SetGoalAsync(string slug, DateOnly? examDate = null)
    {
        var response = await _client.PutAsJsonAsync("/api/study-goal", new { examNoticeSlug = slug, examDate }, Token);
        response.EnsureSuccessStatusCode();
    }

    private async Task SaveGoalAsync(string slug, DateOnly? examDate, string priority = "Normal")
    {
        var response = await _client.PutAsJsonAsync($"/api/study-goals/{slug}", new { examDate, priority }, Token);
        response.EnsureSuccessStatusCode();
    }

    private async Task<DateTimeOffset?> GetPlannedAtAsync()
    {
        await using var db = _api.CreateContext();
        return await db.StudyWeeks.Select(week => week.PlannedAt).SingleAsync(Token);
    }

    private async Task SetRoutineAsync(Time[] availability, Restriction[]? restrictions = null)
    {
        var response = await _client.PutAsJsonAsync(RoutineUrl, new Routine(availability, restrictions ?? []), Token);
        response.EnsureSuccessStatusCode();
    }

    private async Task<Week> GetWeekAsync()
    {
        var response = await _client.PutAsync(WeekUrl, content: null, Token);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync(Token));
        return (await response.Content.ReadFromJsonAsync<Week>(Token))!;
    }

    private async Task AssertRefusedAsync(string reason, string expected)
    {
        var response = await _client.PutAsync(WeekUrl, content: null, Token);

        Assert.AreEqual(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<Problem>(Token);
        Assert.AreEqual(reason, problem!.Reason);
        Assert.Contains(expected, problem.Detail);
    }

    private async Task AnswerAsync(string choice)
    {
        var question = await _client.GetFromJsonAsync<NextQuestion>("/api/practice/questions/next?topic=atos", Token);
        var response = await _client.PostWithKeyAsync(
            IdempotentRequests.AnswersUrl, new { questionId = question!.Id, choice }, Token);
        response.EnsureSuccessStatusCode();
    }

    private async Task<int> CountSessionsSeenByTheAssistantAsync()
    {
        _api.Tutor.ToolCalls = [new("get_study_week")];
        var response = await _client.PostAsJsonAsync("/api/assistant/turns", new { message = "Como está minha semana?" }, Token);
        response.EnsureSuccessStatusCode();
        await response.Content.ReadAsStringAsync(Token);
        using var week = JsonDocument.Parse(_api.Tutor.ToolResults[^1]);
        return week.RootElement.GetProperty("sessions").GetArrayLength();
    }

    private async Task<HttpStatusCode> CompleteAsync(Guid id) =>
        (await _client.PutAsync($"/api/study-plan/sessions/{id}/completion", content: null, Token)).StatusCode;

    private async Task<HttpStatusCode> UndoAsync(Guid id) =>
        (await _client.DeleteAsync($"/api/study-plan/sessions/{id}/completion", Token)).StatusCode;

    private sealed record Time(string DayOfWeek, string StartsAt, string EndsAt);

    private sealed record Restriction(string? DayOfWeek, DateOnly? Date, string? StartsAt, string? EndsAt);

    private sealed record Routine(Time[] Availability, Restriction[] Restrictions);

    private sealed record Session(
        Guid Id,
        DateOnly Date,
        string StartsAt,
        string EndsAt,
        string Kind,
        string? TopicSlug,
        string? TopicName,
        string? SubjectName,
        int ReadingMinutes,
        int QuestionCount,
        string? PracticeMode,
        bool IsCompleted,
        string[] ExamNoticeSlugs);

    private sealed record Forecast(int FreeMinutes, int CoveredTopics, int TotalTopics, decimal CoveredShare);

    private sealed record WeekNotice(string Slug, string Name, DateOnly? ExamDate, Forecast? Forecast);

    private sealed record Week(
        DateOnly StartsOn,
        DateOnly EndsOn,
        DateOnly Today,
        DateOnly? ExamDate,
        DateOnly? MissedOn,
        Session[] Sessions,
        Forecast? Forecast,
        WeekNotice[] ExamNotices);

    private sealed record Problem(string Detail, string Reason);

    private sealed record NextQuestion(Guid Id);
}
