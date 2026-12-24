using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class OwnExamNoticeTests(TestContext testContext)
{
    private const string Ana = "ana@example.com";

    private const string Bia = "bia@example.com";

    private const string AnaNotice = "ana-notice";

    private const string Url = "/api/exam-notices";

    private ApiFactory _api = null!;
    private HttpClient _ana = null!;
    private HttpClient _bia = null!;

    private CancellationToken Token => testContext.CancellationToken;

    [TestInitialize]
    public async Task StartAsync()
    {
        _api = await ApiFactory.CreateAsync(Token);
        await SampleData.LoadAsync(_api, Token);
        _ana = await _api.CreateSignedInClientAsync(Ana, Token);
        _bia = await _api.CreateSignedInClientAsync(Bia, Token);
        await _api.AddOwnNoticeAsync(Ana, AnaNotice, Token);
    }

    [TestCleanup]
    public async Task StopAsync() => await _api.DisposeAsync();

    [TestMethod]
    public async Task List_ShowsAnOwnNoticeOnlyToItsOwner()
    {
        CollectionAssert.AreEquivalent(new[] { "agency", AnaNotice, "court" }, await ListSlugsAsync(_ana));
        CollectionAssert.AreEquivalent(new[] { "agency", "court" }, await ListSlugsAsync(_bia));
    }

    [TestMethod]
    public async Task Detail_OfAnOwnNotice_SaysItIsOwnAndEstimated()
    {
        var notice = await _ana.GetFromJsonAsync<JsonElement>($"{Url}/{AnaNotice}", Token);

        Assert.IsTrue(notice.GetProperty("isOwn").GetBoolean());
        Assert.IsTrue(notice.GetProperty("subjects")[0].GetProperty("isQuestionCountEstimated").GetBoolean());
    }

    [TestMethod]
    [DataRow("GET", $"{Url}/{AnaNotice}")]
    [DataRow("DELETE", $"{Url}/{AnaNotice}")]
    [DataRow("GET", $"/api/study-goals/{AnaNotice}/impact")]
    [DataRow("PUT", $"/api/study-goals/{AnaNotice}")]
    public async Task AnyRoute_WithTheNoticeOfSomebodyElse_Returns404(string method, string url)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), url);
        if (method == "PUT")
        {
            request.Content = JsonContent.Create(new { examDate = (string?)null, priority = "Normal" });
        }

        var response = await _bia.SendAsync(request, Token);

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public async Task Remove_EndsTheGoalAndHidesTheNotice()
    {
        await new StudyScenario(_api, _ana, Token).StudyForAsync(AnaNotice);

        var response = await _ana.DeleteAsync($"{Url}/{AnaNotice}", Token);

        Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode);
        CollectionAssert.AreEquivalent(new[] { "agency", "court" }, await ListSlugsAsync(_ana));
        Assert.AreEqual(HttpStatusCode.NotFound, (await _ana.GetAsync($"{Url}/{AnaNotice}", Token)).StatusCode);
        var goals = await _ana.GetFromJsonAsync<JsonElement>("/api/study-goals", Token);
        Assert.AreEqual(0, goals.GetArrayLength());
        await using var db = _api.CreateContext();
        Assert.IsTrue(await db.ExamNotices.AnyAsync(notice => notice.Slug == AnaNotice, Token));
    }

    [TestMethod]
    public async Task Remove_ASharedNotice_Returns404AndKeepsIt()
    {
        var response = await _ana.DeleteAsync($"{Url}/court", Token);

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        CollectionAssert.Contains(await ListSlugsAsync(_ana), "court");
    }

    [TestMethod]
    public async Task Seed_AfterAnOwnNotice_KeepsItAsItWas()
    {
        await SampleData.LoadAsync(_api, Token);

        var notice = await _ana.GetFromJsonAsync<JsonElement>($"{Url}/{AnaNotice}", Token);

        Assert.AreEqual("Arquivologia", notice.GetProperty("subjects")[0].GetProperty("name").GetString());
    }

    private async Task<string[]> ListSlugsAsync(HttpClient client)
    {
        var notices = await client.GetFromJsonAsync<JsonElement>(Url, Token);
        return [.. notices.EnumerateArray().Select(notice => notice.GetProperty("slug").GetString()!)];
    }
}
