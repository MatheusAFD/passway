using System.Net;
using System.Net.Http.Json;
using static Passway.Integration.Tests.StudyScenario;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class StudyGoalProgressTests(TestContext testContext)
{
    private const string ProgressUrl = "/api/study-goals/progress";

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
    public async Task Progress_WithoutGoals_IsEmpty() => Assert.IsEmpty(await GetProgressAsync());

    [TestMethod]
    public async Task Progress_HasTheSubjectsInOrderWithTheirShares()
    {
        await _ana.StudyForAsync("court");

        var court = Assert.ContainsSingle(await GetProgressAsync());

        Assert.AreEqual(("court", "Tribunal", 0m), (court.ExamNoticeSlug, court.ExamNoticeName, court.StudiedShare));
        CollectionAssert.AreEqual(
            new[] { ("Português", 20, 1m, 0.25m, "crase sintaxe"), ("Direito", 30, 2m, 0.75m, "atos") },
            court.Subjects
                .Select(subject => (
                    subject.Name,
                    subject.QuestionCount,
                    subject.Weight,
                    subject.ExamShare,
                    string.Join(' ', subject.Topics.Select(topic => topic.Slug))))
                .ToArray());
    }

    [TestMethod]
    public async Task Progress_FinishedSession_CountsInEveryNoticeThatAsksForTheTopic()
    {
        await _ana.StudyForAsync("court");
        await _ana.StudyForAsync("agency");
        var id = (await _ana.CreateExtraAsync(15, "crase")).Id;
        await _ana.CompleteAsync(id);

        var progress = await GetProgressAsync();

        CollectionAssert.AreEqual(
            new[] { ("court", 0.125m), ("agency", 1m) },
            progress.Select(notice => (notice.ExamNoticeSlug, notice.StudiedShare)).ToArray());
        var topics = progress[0].Subjects.SelectMany(subject => subject.Topics).ToList();
        CollectionAssert.AreEqual(
            new[] { ("crase", true, "agency"), ("sintaxe", false, ""), ("atos", false, "") },
            topics.Select(topic => (topic.Slug, topic.IsStudied, string.Join(' ', topic.OtherExamNoticeSlugs))).ToArray());
        await _ana.UndoAsync(id);
        Assert.IsTrue((await GetProgressAsync()).All(notice => notice.StudiedShare == 0m));
    }

    [TestMethod]
    public async Task Progress_LoosePracticeOrAnotherPerson_DoesNotCount()
    {
        await _ana.StudyForAsync("court");
        var opened = await _ana.StartAsync((await _ana.CreateExtraAsync(40, "atos")).Id);
        await _ana.AnswerAsync(opened.Questions.Take(1));
        var bia = await SignInAsync(_api, "bia@example.com", Token);
        await bia.StudyForAsync("court");
        await bia.CompleteAsync((await bia.CreateExtraAsync(15, "atos")).Id);

        Assert.AreEqual(0m, Assert.ContainsSingle(await GetProgressAsync()).StudiedShare);
    }

    [TestMethod]
    [DataRow("agency", 0, 1)]
    [DataRow("council", 1, 1)]
    [DataRow("court", 3, 0)]
    public async Task Impact_SeparatesNewTopicsFromTheOnesAlreadyInThePlan(string slug, int newTopics, int sharedTopics)
    {
        await _ana.StudyForAsync("court");

        Assert.AreEqual(new Impact(newTopics, sharedTopics), await GetImpactAsync(slug));
    }

    [TestMethod]
    public async Task Impact_ExamAlreadyHappened_DoesNotCountAsStudying()
    {
        await _ana.StudyForAsync("court", Monday);
        _ana.MoveTo(Monday.AddDays(1), 8);

        Assert.AreEqual(new Impact(NewTopics: 1, SharedTopics: 0), await GetImpactAsync("agency"));
    }

    [TestMethod]
    public async Task Impact_UnknownNotice_Returns404()
    {
        var response = await _ana.Client.GetAsync("/api/study-goals/unknown/impact", Token);

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        Assert.AreEqual("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    private async Task<Notice[]> GetProgressAsync() =>
        (await _ana.Client.GetFromJsonAsync<Notice[]>(ProgressUrl, Token))!;

    private Task<Impact?> GetImpactAsync(string slug) =>
        _ana.Client.GetFromJsonAsync<Impact>($"/api/study-goals/{slug}/impact", Token);

    private sealed record Topic(string Slug, string Name, bool IsStudied, string[] OtherExamNoticeSlugs);

    private sealed record Subject(string Name, int QuestionCount, decimal Weight, decimal ExamShare, Topic[] Topics);

    private sealed record Notice(string ExamNoticeSlug, string ExamNoticeName, decimal StudiedShare, Subject[] Subjects);

    private sealed record Impact(int NewTopics, int SharedTopics);
}
