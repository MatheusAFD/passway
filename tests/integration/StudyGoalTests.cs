using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class StudyGoalTests(TestContext testContext)
{
    private const string Url = "/api/study-goal";

    private ApiFactory _api = null!;
    private HttpClient _client = null!;

    private CancellationToken Token => testContext.CancellationToken;

    [TestInitialize]
    public async Task StartAsync()
    {
        _api = await ApiFactory.CreateAsync(Token);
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

    private Task<HttpResponseMessage> PutAsync(string slug, DateOnly? examDate = null) =>
        _client.PutAsJsonAsync(Url, new { examNoticeSlug = slug, examDate }, Token);

    private Task<Goal?> GetGoalAsync(HttpClient client) => client.GetFromJsonAsync<Goal>(Url, Token);

    private sealed record Goal(string ExamNoticeSlug, string ExamNoticeName, DateOnly? ExamDate);
}
