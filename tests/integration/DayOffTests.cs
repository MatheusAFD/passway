using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using static Passway.Integration.Tests.StudyScenario;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class DayOffTests(TestContext testContext)
{
    private static readonly DateOnly Tuesday = Monday.AddDays(1);
    private static readonly DateOnly Wednesday = Monday.AddDays(2);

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
    public async Task Take_Today_MovesWhatFitsToTheRestOfTheWeek()
    {
        await _ana.PlanMondayAndWednesdayAsync();

        Assert.AreEqual(HttpStatusCode.NoContent, (await TakeAsync(Monday)).StatusCode);

        var week = await GetWeekAsync();
        Assert.AreEqual("03-03 19:00 atos", Describe(week.Sessions));
        CollectionAssert.AreEqual(new[] { Monday }, week.DaysOff);
    }

    [TestMethod]
    public async Task Take_Repeated_KeepsTheWeekAndOneRestriction()
    {
        await _ana.PlanMondayAndWednesdayAsync();
        await TakeAsync(Monday);
        var before = await GetWeekAsync();

        Assert.AreEqual(HttpStatusCode.NoContent, (await TakeAsync(Monday)).StatusCode);

        CollectionAssert.AreEqual(GetIds(before), GetIds(await GetWeekAsync()));
        await using var db = _api.CreateContext();
        Assert.AreEqual(1, await db.StudyRestrictions.CountAsync(Token));
    }

    [TestMethod]
    public async Task Take_Today_IsNotAMissedDayTomorrow()
    {
        await _ana.PlanMondayAndWednesdayAsync();
        _ana.MoveTo(Monday, 21);
        await TakeAsync(Monday);
        var before = await GetWeekAsync();
        _ana.MoveTo(Tuesday, 8);

        var after = await GetWeekAsync();

        Assert.IsNull(after.MissedOn);
        Assert.AreEqual("03-03 19:00 atos", Describe(after.Sessions));
        CollectionAssert.AreEqual(GetIds(before), GetIds(after));
    }

    [TestMethod]
    public async Task Take_StartedSession_StaysWithoutBeingMissedOrCarriedOver()
    {
        var planned = await _ana.PlanMondayAndWednesdayAsync();
        await _ana.StartAsync(planned.Sessions[0].Id);
        await TakeAsync(Monday);
        _ana.MoveTo(Tuesday, 8);

        var tuesday = await GetWeekAsync();
        await TakeAsync(Tuesday);
        var replanned = await GetWeekAsync();

        Assert.IsNull(tuesday.MissedOn);
        Assert.IsNull(replanned.MissedOn);
        Assert.AreEqual(planned.Sessions[0].Id, replanned.Sessions[0].Id);
        Assert.AreEqual("03-01 19:00 atos, 03-03 19:00 atos", Describe(replanned.Sessions));
        var seen = await ReadWeekOfTheAssistantAsync();
        Assert.AreEqual("dayOff", seen.GetProperty("sessions")[0].GetProperty("status").GetString());
        Assert.AreEqual("2027-03-01", seen.GetProperty("daysOff")[0].GetString());
    }

    [TestMethod]
    public async Task Take_FinishedAndExtraSessions_Stay()
    {
        var planned = await _ana.PlanMondayAndWednesdayAsync();
        await _ana.CompleteAsync(planned.Sessions[1].Id);
        var extra = await _ana.CreateExtraAsync(15, "sintaxe");

        await TakeAsync(Monday);

        var week = await GetWeekAsync();
        Assert.AreEqual("03-01 08:00 sintaxe, 03-01 20:00 crase, 03-03 19:00 atos", Describe(week.Sessions));
        Assert.AreEqual(extra.Id, week.Sessions[0].Id);
        Assert.IsTrue(week.Sessions[1].IsCompleted);
    }

    [TestMethod]
    public async Task Take_Today_IsSeenRightAwayByWhatToStudyNow()
    {
        await _ana.PlanMondayAndWednesdayAsync();

        await TakeAsync(Monday);

        var now = await _ana.Client.GetFromJsonAsync<JsonElement>("/api/study-plan/now", Token);
        Assert.AreEqual("NothingPlanned", now.GetProperty("case").GetString());
        Assert.AreEqual("FreeDay", now.GetProperty("reason").GetString());
    }

    [TestMethod]
    public async Task Take_AnotherWeek_LeavesThisOneAloneAndFreesThatDay()
    {
        var before = await _ana.PlanMondayAndWednesdayAsync();

        Assert.AreEqual(HttpStatusCode.NoContent, (await TakeAsync(Monday.AddDays(7))).StatusCode);

        var week = await GetWeekAsync();
        CollectionAssert.AreEqual(before.Sessions.Select(session => session.Id).ToArray(), GetIds(week));
        Assert.IsEmpty(week.DaysOff);
        _ana.MoveTo(Monday.AddDays(7), 8);
        Assert.IsTrue((await GetWeekAsync()).Sessions.All(session => session.Date == Wednesday.AddDays(7)));
    }

    [TestMethod]
    public async Task Take_BeforeHavingAPlan_CountsWhenItIsMade()
    {
        Assert.AreEqual(HttpStatusCode.NoContent, (await TakeAsync(Monday)).StatusCode);
        await _ana.StudyForAsync("court");
        await SetMondayRoutineAsync(new Restriction(DayOfWeek: null, Monday, StartsAt: null, EndsAt: null));

        Assert.IsEmpty((await GetWeekAsync()).Sessions);
    }

    [TestMethod]
    public async Task Take_PastDate_Returns400()
    {
        _ana.MoveTo(Tuesday, 8);

        await AssertBadRequestAsync("Esse dia já passou.", await TakeAsync(Monday));
    }

    [TestMethod]
    public async Task Take_RoutineFull_Returns400()
    {
        await SetMondayRoutineAsync(
        [
            .. Enumerable.Range(1, 50).Select(days =>
                new Restriction(DayOfWeek: null, Monday.AddDays(days), StartsAt: null, EndsAt: null)),
        ]);

        await AssertBadRequestAsync("Sua rotina já tem 50 restrições.", await TakeAsync(Monday));
        Assert.AreEqual(HttpStatusCode.NoContent, (await TakeAsync(Tuesday)).StatusCode);
    }

    [TestMethod]
    public async Task RoutineSavedLater_KeepsTheDayOffThatAlreadyHappened()
    {
        var planned = await _ana.PlanMondayAndWednesdayAsync();
        await _ana.StartAsync(planned.Sessions[0].Id);
        await TakeAsync(Monday);
        _ana.MoveTo(Tuesday, 8);
        await _ana.SetRoutineAsync(("Wednesday", "19:00:00", "19:50:00"));

        var week = await GetWeekAsync();

        Assert.IsNull(week.MissedOn);
        CollectionAssert.AreEqual(new[] { Monday }, week.DaysOff);
    }

    [TestMethod]
    public async Task Cancel_PlansTheDayAgain()
    {
        var before = await _ana.PlanMondayAndWednesdayAsync();
        await TakeAsync(Monday);

        Assert.AreEqual(HttpStatusCode.NoContent, (await CancelAsync(Monday)).StatusCode);

        var after = await GetWeekAsync();
        Assert.AreEqual(Describe(before.Sessions), Describe(after.Sessions));
        Assert.IsEmpty(after.DaysOff);
        Assert.AreEqual(HttpStatusCode.NoContent, (await CancelAsync(Monday)).StatusCode);
        CollectionAssert.AreEqual(GetIds(after), GetIds(await GetWeekAsync()));
    }

    [TestMethod]
    public async Task Cancel_LeavesTheOtherRestrictionsOfTheDay()
    {
        await _ana.StudyForAsync("court");
        await SetMondayRoutineAsync(new Restriction(DayOfWeek: null, Monday, "18:00:00", "20:00:00"));
        await TakeAsync(Monday);

        await CancelAsync(Monday);

        Assert.AreEqual("03-01 20:00 atos", Describe((await GetWeekAsync()).Sessions));
    }

    [TestMethod]
    [DataRow(8, 0)]
    [DataRow(20, 30)]
    public async Task Preview_ThenTake_GivesTheSameWeek(int hour, int minute)
    {
        await StudyEveryNightAsync();
        var planned = await GetWeekAsync();
        await _ana.CompleteAsync(planned.Sessions[0].Id);
        _ana.MoveTo(Tuesday, hour, minute);

        var preview = await PreviewAsync(Wednesday);

        Assert.AreEqual(Describe((await GetWeekAsync()).Sessions), Describe(preview.Now));
        await TakeAsync(Wednesday);
        Assert.AreEqual(Describe((await GetWeekAsync()).Sessions), Describe(preview.After));
        Assert.AreNotEqual(Describe(preview.Now), Describe(preview.After));
    }

    [TestMethod]
    public async Task Preview_AfterAMissedDay_ShowsTheWeekAlreadyReorganized()
    {
        await StudyEveryNightAsync();
        await GetWeekAsync();
        _ana.MoveTo(Tuesday, 8);

        var preview = await PreviewAsync(Wednesday);
        await TakeAsync(Wednesday);

        Assert.AreEqual(Describe((await GetWeekAsync()).Sessions), Describe(preview.After));
        await CancelAsync(Wednesday);
        Assert.AreEqual(Describe((await GetWeekAsync()).Sessions), Describe(preview.Now));
    }

    [TestMethod]
    public async Task Preview_WritesNothing()
    {
        await _ana.PlanMondayAndWednesdayAsync();
        _ana.MoveTo(Tuesday, 8);
        var before = await ReadPlanAsync();

        await PreviewAsync(Wednesday);

        Assert.AreEqual(before, await ReadPlanAsync());
    }

    [TestMethod]
    public async Task Preview_WeekNotPlannedYet_PlansOnlyInMemory()
    {
        await _ana.StudyForAsync("court");
        await _ana.SetRoutineAsync(("Monday", "19:00:00", "20:30:00"), ("Wednesday", "19:00:00", "19:50:00"));

        var preview = await PreviewAsync(Monday);

        Assert.AreEqual("03-01 19:00 atos, 03-01 20:00 crase, 03-03 19:00 Review", Describe(preview.Now));
        Assert.AreEqual("03-03 19:00 atos", Describe(preview.After));
        await using var db = _api.CreateContext();
        Assert.IsFalse(await db.StudyWeeks.AnyAsync(Token));
    }

    [TestMethod]
    public async Task Preview_NamesTheTopicsThatNoLongerFit()
    {
        await _ana.PlanMondayAndWednesdayAsync();

        var preview = await PreviewAsync(Monday);

        Assert.AreEqual(Monday, preview.Date);
        Assert.AreEqual(
            new PreviewTopic("crase", "Crase", "Língua Portuguesa"), Assert.ContainsSingle(preview.DroppedTopics));
    }

    [TestMethod]
    public async Task Preview_TopicFinishedThisWeek_StillFits()
    {
        var planned = await _ana.PlanMondayAndWednesdayAsync();
        await _ana.CompleteAsync(planned.Sessions[1].Id);

        Assert.IsEmpty((await PreviewAsync(Monday)).DroppedTopics);
    }

    [TestMethod]
    public async Task Preview_DayAlreadyOff_ChangesNothing()
    {
        await _ana.PlanMondayAndWednesdayAsync();
        await TakeAsync(Monday);

        var preview = await PreviewAsync(Monday);

        Assert.AreEqual(Describe(preview.Now), Describe(preview.After));
        Assert.IsEmpty(preview.DroppedTopics);
    }

    [TestMethod]
    [DataRow("2027-03-01", "Esse dia já passou.")]
    [DataRow("2027-03-08", "Só dá para ver antes")]
    public async Task Preview_DateOutsideTheRestOfTheWeek_Returns400(string date, string expected)
    {
        await _ana.PlanMondayAndWednesdayAsync();
        _ana.MoveTo(Tuesday, 8);

        await AssertBadRequestAsync(expected, await GetPreviewAsync(date));
    }

    [TestMethod]
    [DataRow("GET", "/preview")]
    [DataRow("PUT", "")]
    [DataRow("DELETE", "")]
    public async Task AnyRoute_NotADate_Returns400(string method, string suffix)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), $"/api/study-plan/days-off/amanha{suffix}");

        await AssertBadRequestAsync(expected: null, await _ana.Client.SendAsync(request, Token));
    }

    [TestMethod]
    public async Task Preview_WithoutAPlan_Returns409WithTheReason()
    {
        await AssertRefusedAsync("NoExamNotice");
        await _ana.StudyForAsync("court");
        await AssertRefusedAsync("NoRoutine");
        await _ana.StudyForAsync("court", Monday);
        _ana.MoveTo(Tuesday, 8);
        await AssertRefusedAsync("ExamPassed");
    }

    [TestMethod]
    public async Task Take_OfOnePerson_DoesNotTouchAnother()
    {
        var before = await _ana.PlanMondayAndWednesdayAsync();
        var bia = await SignInAsync(_api, "bia@example.com", Token);

        await bia.Client.PutAsync($"/api/study-plan/days-off/{Monday:yyyy-MM-dd}", content: null, Token);
        await bia.Client.DeleteAsync($"/api/study-plan/days-off/{Monday:yyyy-MM-dd}", Token);

        CollectionAssert.AreEqual(
            before.Sessions.Select(session => session.Id).ToArray(), GetIds(await GetWeekAsync()));
    }

    private static string Describe(IEnumerable<PlannedSession> sessions) => string.Join(
        ", ", sessions.Select(session => $"{session.Date:MM-dd} {session.StartsAt[..5]} {session.TopicSlug ?? session.Kind}"));

    private static string Describe(IEnumerable<WeekSession> sessions) => string.Join(
        ", ", sessions.Select(session => $"{session.Date:MM-dd} {session.StartsAt[..5]} {session.TopicSlug ?? "Review"}"));

    private static Guid[] GetIds(PlannedWeek week) => [.. week.Sessions.Select(session => session.Id)];

    private async Task StudyEveryNightAsync()
    {
        string[] days = ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday"];
        await _ana.StudyForAsync("court");
        await _ana.SetRoutineAsync([.. days.Select(day => (day, "19:00:00", "20:50:00"))]);
    }

    private async Task SetMondayRoutineAsync(params Restriction[] restrictions)
    {
        var availability = new[] { new { dayOfWeek = "Monday", startsAt = "19:00:00", endsAt = "20:30:00" } };
        var response = await _ana.Client.PutAsJsonAsync(
            "/api/study-plan/routine", new { availability, restrictions }, Token);
        response.EnsureSuccessStatusCode();
    }

    private Task<HttpResponseMessage> TakeAsync(DateOnly date) =>
        _ana.Client.PutAsync($"/api/study-plan/days-off/{date:yyyy-MM-dd}", content: null, Token);

    private Task<HttpResponseMessage> CancelAsync(DateOnly date) =>
        _ana.Client.DeleteAsync($"/api/study-plan/days-off/{date:yyyy-MM-dd}", Token);

    private Task<HttpResponseMessage> GetPreviewAsync(string date) =>
        _ana.Client.GetAsync($"/api/study-plan/days-off/{date}/preview", Token);

    private async Task<Preview> PreviewAsync(DateOnly date)
    {
        var response = await GetPreviewAsync($"{date:yyyy-MM-dd}");
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync(Token));
        return (await response.Content.ReadFromJsonAsync<Preview>(Token))!;
    }

    private async Task<PlannedWeek> GetWeekAsync()
    {
        var response = await _ana.Client.PutAsync("/api/study-plan/week", content: null, Token);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<PlannedWeek>(Token))!;
    }

    private async Task<string> ReadPlanAsync()
    {
        await using var db = _api.CreateContext();
        var plannedAt = await db.StudyWeeks.Select(week => week.PlannedAt).SingleAsync(Token);
        var ids = await db.StudySessions.OrderBy(session => session.Id).Select(session => session.Id).ToListAsync(Token);
        return $"{plannedAt} {await db.StudyRestrictions.CountAsync(Token)} {string.Join(',', ids)}";
    }

    private async Task<JsonElement> ReadWeekOfTheAssistantAsync()
    {
        _api.Tutor.ToolCalls = [new("get_study_week")];
        var response = await _ana.Client.PostAsJsonAsync("/api/assistant/turns", new { message = "Oi" }, Token);
        response.EnsureSuccessStatusCode();
        await response.Content.ReadAsStringAsync(Token);
        return JsonSerializer.Deserialize<JsonElement>(_api.Tutor.ToolResults[^1]);
    }

    private async Task AssertBadRequestAsync(string? expected, HttpResponseMessage response)
    {
        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.AreEqual("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        if (expected is not null)
        {
            var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Token);
            Assert.Contains(expected, problem.GetProperty("detail").GetString()!);
        }
    }

    private async Task AssertRefusedAsync(string reason)
    {
        var response = await GetPreviewAsync($"{Tuesday:yyyy-MM-dd}");

        Assert.AreEqual(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Token);
        Assert.AreEqual(reason, problem.GetProperty("reason").GetString());
    }

    private sealed record Restriction(string? DayOfWeek, DateOnly? Date, string? StartsAt, string? EndsAt);

    private sealed record PlannedSession(
        Guid Id, DateOnly Date, string StartsAt, string Kind, string? TopicSlug, bool IsCompleted);

    private sealed record PlannedWeek(DateOnly? MissedOn, DateOnly[] DaysOff, PlannedSession[] Sessions);

    private sealed record PreviewTopic(string Slug, string Name, string SubjectName);

    private sealed record Preview(
        DateOnly Date, PlannedSession[] Now, PlannedSession[] After, PreviewTopic[] DroppedTopics);
}
