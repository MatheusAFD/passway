using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Passway.Data.Entities;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class SimilarTopicTests(TestContext testContext)
{
    private const string Ana = "ana@example.com";

    private const string OwnNotice = "own";

    private const string OwnTopic = "own-topic";

    private ApiFactory _api = null!;
    private StudyScenario _scenario = null!;

    private CancellationToken Token => testContext.CancellationToken;

    [TestInitialize]
    public async Task StartAsync()
    {
        _api = await ApiFactory.CreateAsync(Token);
        _scenario = await StudyScenario.CreateAsync(_api, Token);
        await _api.AddOwnNoticeAsync(Ana, OwnNotice, Token);
        await using var db = _api.CreateContext();
        db.TopicSimilarities.Add(new TopicSimilarity
        {
            Topic = await db.Topics.SingleAsync(topic => topic.Slug == OwnTopic, Token),
            KnownTopic = await db.Topics.SingleAsync(topic => topic.Slug == "atos", Token),
            Difference = "Pede protocolo.",
        });
        await db.SaveChangesAsync(Token);
        await _scenario.StudyForAsync("court");
    }

    [TestCleanup]
    public async Task StopAsync() => await _api.DisposeAsync();

    [TestMethod]
    public async Task Session_OfTheKnownTopic_SaysWhatChangesInTheOtherNotice()
    {
        await _scenario.StudyForAsync(OwnNotice);

        var session = await CreateSessionAsync("atos");

        Assert.AreEqual(
            """[{"topicName":"Protocolo","difference":"Pede protocolo.","examNoticeSlugs":["own"]}]""",
            session["similarTopics"]!.ToJsonString());
    }

    [TestMethod]
    public async Task Session_OfTheNewTopic_NamesTheKnownOne()
    {
        await _scenario.StudyForAsync(OwnNotice);

        var session = await CreateSessionAsync(OwnTopic);

        Assert.AreEqual(
            """[{"topicName":"Atos administrativos","difference":null,"examNoticeSlugs":["court"]}]""",
            session["similarTopics"]!.ToJsonString());
    }

    [TestMethod]
    public async Task Session_OtherNoticeNotStudied_SaysNothing()
    {
        var session = await CreateSessionAsync("atos");

        Assert.IsEmpty(session["similarTopics"]!.AsArray());
    }

    [TestMethod]
    public async Task Week_ShowsTheSimilarTopicsOfEachSession()
    {
        await _scenario.StudyForAsync(OwnNotice);
        await _scenario.SetRoutineAsync(("Monday", "19:00:00", "22:00:00"), ("Wednesday", "19:00:00", "22:00:00"));
        await _scenario.PlanWeekAsync();
        var response = await _scenario.Client.PutAsync("/api/study-plan/week", content: null, Token);

        var week = (await response.Content.ReadFromJsonAsync<JsonNode>(Token))!;

        var ofKnownTopic = week["sessions"]!.AsArray()
            .Where(session => session!["topicSlug"]?.GetValue<string>() == "atos")
            .ToList();
        Assert.IsNotEmpty(ofKnownTopic);
        Assert.IsTrue(ofKnownTopic.All(
            session => session!["similarTopics"]![0]!["topicName"]!.GetValue<string>() == "Protocolo"));
    }

    private async Task<JsonNode> CreateSessionAsync(string topicSlug)
    {
        var response = await _scenario.TryCreateAsync(minutes: 40, topicSlug);
        var body = await response.Content.ReadAsStringAsync(Token);
        Assert.IsTrue(response.IsSuccessStatusCode, body);
        var id = JsonDocument.Parse(body).RootElement.GetProperty("id").GetGuid();
        return (await _scenario.Client.GetFromJsonAsync<JsonNode>($"{StudyScenario.SessionsUrl}/{id}", Token))!;
    }
}
