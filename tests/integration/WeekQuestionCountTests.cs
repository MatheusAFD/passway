using Microsoft.EntityFrameworkCore;
using static Passway.Integration.Tests.StudyScenario;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class WeekQuestionCountTests(TestContext testContext)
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
    public async Task Week_BeforeStarting_CountsWhatStartingWouldGive()
    {
        await _ana.PlanMondayAndWednesdayAsync();
        await _ana.AnswerAsync(await FindQuestionAsync("atos 1"), "E");
        await _ana.AnswerAsync(await FindQuestionAsync("sintaxe 6"), "E");
        await _ana.AnswerAsync(await FindQuestionAsync("sintaxe 7"));

        var planned = (await _ana.PlanWeekAsync()).Sessions;

        CollectionAssert.AreEqual(
            new[] { ("atos", 4, 1), ("crase", 6, 4), (null, 2, 0) },
            planned.Select(session => (session.TopicSlug, session.QuestionCount, session.OutsideTopicCount)).ToArray());
        foreach (var session in planned)
        {
            var started = await _ana.StartAsync(session.Id);
            Assert.AreEqual(started.Questions.Length, session.QuestionCount);
            Assert.AreEqual(started.OutsideTopicCount, session.OutsideTopicCount);
            Assert.AreEqual(started.ReadingMinutes, session.ReadingMinutes);
        }
    }

    [TestMethod]
    public async Task Week_AfterStarting_CountsTheSavedQuestions()
    {
        var id = (await _ana.PlanMondayAndWednesdayAsync()).Sessions[0].Id;
        await _ana.StartAsync(id);
        await _ana.AnswerAsync(await FindQuestionAsync("sintaxe 6"), "E");
        await _ana.AnswerAsync(await FindQuestionAsync("sintaxe 7"), "E");

        var session = (await _ana.PlanWeekAsync()).Sessions.Single(session => session.Id == id);

        Assert.AreEqual((3, 0, 44), (session.QuestionCount, session.OutsideTopicCount, session.ReadingMinutes));
    }

    [TestMethod]
    public async Task Week_SavedQuestionVoidedLater_CountsWhatTheSessionShows()
    {
        var id = (await _ana.PlanMondayAndWednesdayAsync()).Sessions[1].Id;
        await _ana.StartAsync(id);
        await using (var db = _api.CreateContext())
        {
            await db.Questions
                .Where(question => question.Statement == "sintaxe 6")
                .ExecuteUpdateAsync(setters => setters.SetProperty(question => question.IsVoided, true), Token);
        }

        var session = (await _ana.PlanWeekAsync()).Sessions.Single(session => session.Id == id);

        Assert.AreEqual((5, 3), (session.QuestionCount, session.OutsideTopicCount));
        Assert.HasCount(session.QuestionCount, (await _ana.GetSessionAsync(id)).Questions);
    }

    private async Task<Guid> FindQuestionAsync(string statement)
    {
        await using var db = _api.CreateContext();
        return await db.Questions
            .Where(question => question.Statement == statement)
            .Select(question => question.Id)
            .SingleAsync(Token);
    }
}
