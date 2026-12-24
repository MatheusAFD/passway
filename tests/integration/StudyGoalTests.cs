using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class StudyGoalTests(TestContext testContext)
{
    private const string Url = "/api/study-goal";

    private const string ListUrl = "/api/study-goals";

    private ApiFactory _api = null!;
    private HttpClient _client = null!;

    private CancellationToken Token => testContext.CancellationToken;

    [TestInitialize]
    public async Task StartAsync()
    {
        _api = await ApiFactory.CreateAsync(Token);
        MoveTo(new DateOnly(2027, 3, 1));
        await SampleData.LoadAsync(_api, Token);
        _client = await _api.CreateSignedInClientAsync("ana@example.com", Token);
    }

    [TestCleanup]
    public async Task StopAsync() => await _api.DisposeAsync();

    [TestMethod]
    public async Task Get_WithoutLogin_Returns401()
    {
        var response = await _api.CreateBrowser().GetAsync(Url, Token);

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    public async Task Get_NothingChosen_Returns204()
    {
        var response = await _client.GetAsync(Url, Token);

        Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode);
    }

    [TestMethod]
    public async Task Put_WithoutDate_UsesExamNoticeDate()
    {
        var response = await PutAsync("court");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual(new Goal("court", "Tribunal", new DateOnly(2027, 6, 14)), await GetGoalAsync(_client));
    }

    [TestMethod]
    public async Task Put_ThenAnotherExamNotice_ReplacesChoice()
    {
        await PutAsync("court", new DateOnly(2027, 5, 1));

        await PutAsync("agency");

        Assert.AreEqual(new Goal("agency", "Agência", null), await GetGoalAsync(_client));
        await using var db = _api.CreateContext();
        Assert.AreEqual(1, await db.StudyGoals.CountAsync(Token));
    }

    [TestMethod]
    public async Task Put_TwoAtOnce_KeepsSingleRow()
    {
        var responses = await Task.WhenAll(PutAsync("court"), PutAsync("court"));

        Assert.IsTrue(responses.All(response => response.StatusCode == HttpStatusCode.OK));
        await using var db = _api.CreateContext();
        Assert.AreEqual(1, await db.StudyGoals.CountAsync(Token));
    }

    [TestMethod]
    [DataRow("2027-03-08", HttpStatusCode.BadRequest)]
    [DataRow("2027-03-09", HttpStatusCode.OK)]
    [DataRow("2032-03-09", HttpStatusCode.OK)]
    [DataRow("2032-03-10", HttpStatusCode.BadRequest)]
    public async Task Put_ExamDate_IsComparedWithTodayInSaoPaulo(string date, HttpStatusCode expected)
    {
        _api.Clock.Now = new DateTimeOffset(2027, 3, 10, 2, 0, 0, TimeSpan.Zero);
        var client = await _api.CreateSignedInClientAsync("bia@example.com", Token);

        var response = await client.PutAsJsonAsync(
            Url,
            new { examNoticeSlug = "court", examDate = date },
            Token);

        Assert.AreEqual(expected, response.StatusCode);
    }

    [TestMethod]
    public async Task Put_UnknownExamNotice_Returns404()
    {
        var response = await PutAsync("nope");

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public async Task Goal_OfOneUser_IsInvisibleToAnother()
    {
        await PutAsync("court");
        var other = await _api.CreateSignedInClientAsync("bia@example.com", Token);

        var response = await other.GetAsync(Url, Token);

        Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode);
    }

    [TestMethod]
    public async Task Get_SeveralGoals_ReturnsTheNearestUpcomingExam()
    {
        await SaveAsync("court", new DateOnly(2027, 6, 14));
        await SaveAsync("agency", new DateOnly(2027, 5, 2));

        Assert.AreEqual(new Goal("agency", "Agência", new DateOnly(2027, 5, 2)), await GetGoalAsync(_client));
    }

    [TestMethod]
    public async Task Put_ExamNoticeAlreadyStudied_ChangesOnlyItsDate()
    {
        await SaveAsync("court", examDate: null, "High");
        await SaveAsync("agency", new DateOnly(2027, 5, 2));

        await PutAsync("court", new DateOnly(2027, 7, 1));

        await AssertGoalsAsync(
            new("agency", "Agência", new DateOnly(2027, 5, 2), HasOwnExamDate: true, HasExamPassed: false, "Normal"),
            new("court", "Tribunal", new DateOnly(2027, 7, 1), HasOwnExamDate: true, HasExamPassed: false, "High"));
    }

    [TestMethod]
    public async Task Put_NewExamNotice_ReplacesEveryOther()
    {
        await LoadFourNoticesAsync();
        await SaveAsync("court");
        await SaveAsync("agency");
        await SaveAsync("police");

        var response = await PutAsync("council");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("council", Assert.ContainsSingle(await ListAsync()).ExamNoticeSlug);
    }

    [TestMethod]
    [DataRow("nope", "2027-05-02", HttpStatusCode.NotFound)]
    [DataRow("agency", "2020-01-01", HttpStatusCode.BadRequest)]
    public async Task Put_Refused_KeepsTheOtherGoals(string slug, string examDate, HttpStatusCode expected)
    {
        await SaveAsync("court");

        var response = await _client.PutAsJsonAsync(Url, new { examNoticeSlug = slug, examDate }, Token);

        Assert.AreEqual(expected, response.StatusCode);
        Assert.AreEqual("court", Assert.ContainsSingle(await ListAsync()).ExamNoticeSlug);
    }

    [TestMethod]
    public async Task List_NothingChosen_IsEmpty()
    {
        Assert.IsEmpty(await ListAsync());
    }

    [TestMethod]
    public async Task List_SeveralGoals_PutsUpcomingThenUndatedThenPassed()
    {
        await LoadFourNoticesAsync();
        await SaveAsync("police", new DateOnly(2027, 3, 5));
        await SaveAsync("agency");
        await SaveAsync("court", examDate: null, "High");
        MoveTo(new DateOnly(2027, 3, 6));

        await AssertGoalsAsync(
            new("court", "Tribunal", new DateOnly(2027, 6, 14), HasOwnExamDate: false, HasExamPassed: false, "High"),
            new("agency", "Agência", ExamDate: null, HasOwnExamDate: false, HasExamPassed: false, "Normal"),
            new("police", "Polícia", new DateOnly(2027, 3, 5), HasOwnExamDate: true, HasExamPassed: true, "Normal"));
    }

    [TestMethod]
    public async Task List_SameExamDate_IsOrderedByName()
    {
        await SaveAsync("court", new DateOnly(2027, 5, 2));
        await SaveAsync("agency", new DateOnly(2027, 5, 2));

        CollectionAssert.AreEqual(
            new[] { "agency", "court" },
            (await ListAsync()).Select(goal => goal.ExamNoticeSlug).ToArray());
    }

    [TestMethod]
    public async Task List_OnTheExamDay_HasNotPassedYet()
    {
        await SaveAsync("court", new DateOnly(2027, 3, 5));
        MoveTo(new DateOnly(2027, 3, 5));

        Assert.IsFalse(Assert.ContainsSingle(await ListAsync()).HasExamPassed);
    }

    [TestMethod]
    public async Task Save_AgainTheSameExamNotice_UpdatesIt()
    {
        await SaveAsync("court", new DateOnly(2027, 5, 2), "High");

        var response = await SaveAsync("court");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var expected = new StudyGoal(
            "court", "Tribunal", new DateOnly(2027, 6, 14), HasOwnExamDate: false, HasExamPassed: false, "Normal");
        Assert.AreEqual(expected, await response.Content.ReadFromJsonAsync<StudyGoal>(Token));
        await AssertGoalsAsync(expected);
    }

    [TestMethod]
    public async Task Save_FourthExamNotice_Returns409AndKeepsTheThree()
    {
        await LoadFourNoticesAsync();
        await SaveAsync("court");
        await SaveAsync("agency");
        await SaveAsync("police");

        var response = await SaveAsync("council");

        Assert.AreEqual(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Token);
        Assert.AreEqual(
            "Você já estuda para 3 editais. Remova um para adicionar outro.",
            problem.GetProperty("detail").GetString());
        Assert.HasCount(3, await ListAsync());
        Assert.AreEqual(HttpStatusCode.OK, (await SaveAsync("police", examDate: null, "High")).StatusCode);
    }

    [TestMethod]
    public async Task Save_FourAtOnce_KeepsThree()
    {
        await LoadFourNoticesAsync();

        var responses = await Task.WhenAll(
            SaveAsync("court"), SaveAsync("agency"), SaveAsync("police"), SaveAsync("council"));

        Assert.AreEqual(3, responses.Count(response => response.StatusCode == HttpStatusCode.OK));
        Assert.AreEqual(1, responses.Count(response => response.StatusCode == HttpStatusCode.Conflict));
        Assert.HasCount(3, await ListAsync());
    }

    [TestMethod]
    public async Task Remove_WhileAnotherRequestOfThePersonRuns_WaitsForIt()
    {
        await SaveAsync("court");
        await using var db = _api.CreateContext();
        await using var transaction = await db.Database.BeginTransactionAsync(Token);
        await db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Users" FOR NO KEY UPDATE""", Token);

        var removal = _client.DeleteAsync($"{ListUrl}/court", Token);
        var first = await Task.WhenAny(removal, Task.Delay(TimeSpan.FromMilliseconds(500), Token));

        Assert.AreNotSame(removal, first);
        await transaction.CommitAsync(Token);
        Assert.AreEqual(HttpStatusCode.NoContent, (await removal).StatusCode);
    }

    [TestMethod]
    public async Task Save_AnotherExamNotice_KeepsTheDatesOfTheOthers()
    {
        await SaveAsync("court", new DateOnly(2027, 5, 2), "High");

        await SaveAsync("agency");

        await AssertGoalsAsync(
            new("court", "Tribunal", new DateOnly(2027, 5, 2), HasOwnExamDate: true, HasExamPassed: false, "High"),
            new("agency", "Agência", ExamDate: null, HasOwnExamDate: false, HasExamPassed: false, "Normal"));
    }

    [TestMethod]
    public async Task Save_WithoutSayingTheDate_Returns400AndKeepsIt()
    {
        await SaveAsync("court", new DateOnly(2027, 5, 2));

        var response = await _client.PutAsJsonAsync($"{ListUrl}/court", new { priority = "High" }, Token);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.AreEqual(new DateOnly(2027, 5, 2), Assert.ContainsSingle(await ListAsync()).ExamDate);
    }

    [TestMethod]
    public async Task Save_UnknownExamNotice_Returns404()
    {
        Assert.AreEqual(HttpStatusCode.NotFound, (await SaveAsync("nope")).StatusCode);
    }

    [TestMethod]
    [DataRow("2027-02-28", "Normal")]
    [DataRow("2032-03-02", "Normal")]
    [DataRow("2027-05-02", "Urgent")]
    [DataRow("2027-05-02", 7)]
    public async Task Save_InvalidInput_Returns400(string examDate, object priority)
    {
        var response = await _client.PutAsJsonAsync($"{ListUrl}/court", new { examDate, priority }, Token);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.IsEmpty(await ListAsync());
    }

    [TestMethod]
    public async Task Remove_StudiedNotice_KeepsTheOthers()
    {
        await SaveAsync("court");
        await SaveAsync("agency");

        var response = await _client.DeleteAsync($"{ListUrl}/court", Token);

        Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode);
        Assert.AreEqual("agency", Assert.ContainsSingle(await ListAsync()).ExamNoticeSlug);
    }

    [TestMethod]
    public async Task Remove_NoticeOnlySomeoneElseStudies_Returns404()
    {
        await SaveAsync("court");
        var other = await _api.CreateSignedInClientAsync("bia@example.com", Token);

        var response = await other.DeleteAsync($"{ListUrl}/court", Token);

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        Assert.HasCount(1, await ListAsync());
    }

    private void MoveTo(DateOnly date) => _api.Clock.Now = new DateTimeOffset(date, new TimeOnly(12, 0), TimeSpan.Zero);

    private Task LoadFourNoticesAsync() => SampleData.LoadAsync(
        _api,
        [
            SampleData.Court,
            SampleData.Agency,
            SampleData.Court with { Slug = "police", Name = "Polícia" },
            SampleData.Court with { Slug = "council", Name = "Conselho" },
        ],
        exams: [],
        Token);

    private Task<HttpResponseMessage> SaveAsync(
        string slug,
        DateOnly? examDate = null,
        string priority = "Normal") =>
        _client.PutAsJsonAsync($"{ListUrl}/{slug}", new { examDate, priority }, Token);

    private async Task<StudyGoal[]> ListAsync() => (await _client.GetFromJsonAsync<StudyGoal[]>(ListUrl, Token))!;

    private async Task AssertGoalsAsync(params StudyGoal[] expected) =>
        CollectionAssert.AreEqual(expected, await ListAsync());

    private Task<HttpResponseMessage> PutAsync(string slug, DateOnly? examDate = null) =>
        _client.PutAsJsonAsync(Url, new { examNoticeSlug = slug, examDate }, Token);

    private Task<Goal?> GetGoalAsync(HttpClient client) => client.GetFromJsonAsync<Goal>(Url, Token);

    private sealed record StudyGoal(
        string ExamNoticeSlug,
        string ExamNoticeName,
        DateOnly? ExamDate,
        bool HasOwnExamDate,
        bool HasExamPassed,
        string Priority);

    private sealed record Goal(string ExamNoticeSlug, string ExamNoticeName, DateOnly? ExamDate);
}
