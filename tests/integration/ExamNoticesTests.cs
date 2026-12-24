using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class ExamNoticesTests(TestContext testContext)
{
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
    [DataRow("/api/exam-notices")]
    [DataRow("/api/exam-notices/court")]
    public async Task Get_WithoutLogin_Returns401(string url)
    {
        var response = await _api.CreateBrowser().GetAsync(url, Token);

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    public async Task List_ReturnsSummariesSortedByName()
    {
        var notices = await _client.GetFromJsonAsync<JsonElement>("/api/exam-notices", Token);

        Assert.AreEqual(
            """[{"slug":"agency","name":"Agência","organization":"AG","board":"Cebraspe","year":2027,"examDate":null,"subjectCount":1,"isOwn":false},{"slug":"court","name":"Tribunal","organization":"TJ","board":"FGV","year":2027,"examDate":"2027-06-14","subjectCount":2,"isOwn":false}]""",
            JsonSerializer.Serialize(notices, JsonOptions));
    }

    [TestMethod]
    public async Task Detail_ReturnsSubjectsInOrderWithShares()
    {
        var notice = await _client.GetFromJsonAsync<JsonElement>("/api/exam-notices/court", Token);

        var subjects = notice.GetProperty("subjects").EnumerateArray().ToArray();
        CollectionAssert.AreEqual(
            new[] { "Português", "Direito" },
            subjects.Select(subject => subject.GetProperty("name").GetString()).ToArray());
        CollectionAssert.AreEqual(
            new[] { 0.25m, 0.75m },
            subjects.Select(subject => subject.GetProperty("examShare").GetDecimal()).ToArray());
        var items = subjects[0].GetProperty("items").EnumerateArray().ToArray();
        CollectionAssert.AreEqual(
            new[] { "Crase e sintaxe", "Crase" },
            items.Select(item => item.GetProperty("text").GetString()).ToArray());
        CollectionAssert.AreEqual(
            new[] { "Crase", "Sintaxe" },
            items[0].GetProperty("topics").EnumerateArray()
                .Select(topic => topic.GetProperty("name").GetString())
                .ToArray());
    }

    [TestMethod]
    public async Task Detail_UnknownSlug_Returns404()
    {
        var response = await _client.GetAsync("/api/exam-notices/nope", Token);

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };
}
