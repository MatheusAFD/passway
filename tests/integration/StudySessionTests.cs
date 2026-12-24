using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using static Passway.Integration.Tests.StudyScenario;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class StudySessionTests(TestContext testContext)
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
    public async Task Create_ChosenTopic_IsAnExtraSessionOfNow()
    {
        await _ana.StudyForAsync("court");
        _ana.MoveTo(Monday, 10, 7);

        var response = await _ana.TryCreateAsync(40, "crase");

        var session = (await response.Content.ReadFromJsonAsync<Session>(Token))!;
        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
        Assert.AreEqual($"{SessionsUrl}/{session.Id}", response.Headers.Location!.ToString());
        Assert.AreEqual(
            ("Study", Monday, "10:07:00", "10:47:00", 40, true, "crase"),
            (session.Kind, session.Date, session.StartsAt, session.EndsAt, session.Minutes, session.IsExtra, session.TopicSlug));
        CollectionAssert.AreEqual(new[] { "court" }, session.ExamNoticeSlugs);
        Assert.IsNull(session.StartedAt);
        Assert.IsNull(session.ReadingMinutes);
        Assert.IsEmpty(session.Questions);
    }

    [TestMethod]
    public async Task Create_SentAgain_IsTheSameSession()
    {
        await _ana.StudyForAsync("court");
        var key = Guid.NewGuid();

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => _ana.TryCreateAsync(15, key: key)));

        Assert.IsTrue(responses.All(response => response.StatusCode == HttpStatusCode.Created));
        var sessions = await Task.WhenAll(
            responses.Select(response => response.Content.ReadFromJsonAsync<Session>(Token)));
        Assert.HasCount(1, sessions.Select(session => session!.Id).Distinct().ToArray());
        await using var db = _api.CreateContext();
        Assert.AreEqual(1, await db.StudySessions.CountAsync(Token));
    }

    [TestMethod]
    [DataRow(40, "crase")]
    [DataRow(15, "sintaxe")]
    public async Task Create_KeyOfAnotherSession_Returns422(int minutes, string topicSlug)
    {
        await _ana.StudyForAsync("court");
        var key = Guid.NewGuid();
        await _ana.TryCreateAsync(15, "crase", key);

        var response = await _ana.TryCreateAsync(minutes, topicSlug, key);

        Assert.AreEqual(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [TestMethod]
    public async Task Create_WithoutTopic_TakesTheHighestPriority()
    {
        await _ana.StudyForAsync("court");

        Assert.AreEqual("atos", (await _ana.CreateExtraAsync(15)).TopicSlug);
    }

    [TestMethod]
    public async Task Create_CloseToMidnight_KeepsItsLength()
    {
        await _ana.StudyForAsync("court");
        _ana.MoveTo(Monday, 23, 30);

        var session = await _ana.CreateExtraAsync(60, "sintaxe");

        Assert.AreEqual((Monday, "00:30:00", 60), (session.Date, session.EndsAt, session.Minutes));
        Assert.HasCount(12, (await _ana.StartAsync(session.Id)).Questions);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(30)]
    [DataRow(61)]
    public async Task Create_OtherLength_Returns400(int minutes)
    {
        await _ana.StudyForAsync("court");

        Assert.AreEqual(HttpStatusCode.BadRequest, (await _ana.TryCreateAsync(minutes)).StatusCode);
    }

    [TestMethod]
    [DataRow("crimes")]
    [DataRow("unknown")]
    public async Task Create_TopicOutsideTheNotices_Returns404(string topicSlug)
    {
        await _ana.StudyForAsync("court");

        Assert.AreEqual(HttpStatusCode.NotFound, (await _ana.TryCreateAsync(15, topicSlug)).StatusCode);
    }

    [TestMethod]
    public async Task Create_WithoutExamNotice_Returns409WithTheReason()
    {
        await AssertRefusedAsync("NoExamNotice");
    }

    [TestMethod]
    public async Task Create_EveryExamHappened_NeedsAChosenTopic()
    {
        await _ana.StudyForAsync("court", Monday);
        _ana.MoveTo(Monday.AddDays(1), 8);

        await AssertRefusedAsync("ExamPassed");
        Assert.AreEqual("atos", (await _ana.CreateExtraAsync(15, "atos")).TopicSlug);
    }

    [TestMethod]
    public async Task Start_HidesTheCorrectChoices()
    {
        await _ana.StudyForAsync("court");
        var id = (await _ana.CreateExtraAsync(15, "atos")).Id;

        var json = await (await _ana.TryStartAsync(id)).Content.ReadAsStringAsync(Token);

        Assert.Contains("atos 1", json);
        Assert.DoesNotContain("correct", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(
            "correct",
            await _ana.Client.GetStringAsync($"{SessionsUrl}/{id}", Token),
            StringComparison.OrdinalIgnoreCase);
    }

    [TestMethod]
    public async Task Start_TooFewInTheTopic_CompletesAndSaysHowMany()
    {
        await _ana.StudyForAsync("court");
        var mistake = await FindQuestionAsync(2);
        await _ana.AnswerAsync(mistake, "E");

        var session = await _ana.StartAsync((await _ana.CreateExtraAsync(40, "crase")).Id);

        CollectionAssert.AreEqual(
            new[] { "crase 4", "crase 5", "atos 2", "sintaxe 6", "sintaxe 7", "sintaxe 8", "sintaxe 9", "sintaxe 10" },
            Statements(session));
        Assert.AreEqual((6, 24), (session.OutsideTopicCount, session.ReadingMinutes));
        Assert.IsTrue(session.Questions.All(question => question.Choice is null && question.Result is null));
    }

    [TestMethod]
    public async Task Start_Again_ReturnsTheSameQuestions()
    {
        await _ana.StudyForAsync("court");
        var id = (await _ana.CreateExtraAsync(15, "crase")).Id;
        var first = await _ana.StartAsync(id);
        await _ana.AnswerAsync(first.Questions[0].Question.Id);

        var again = await _ana.StartAsync(id);

        CollectionAssert.AreEqual(Statements(first), Statements(again));
        Assert.AreEqual(first.StartedAt, again.StartedAt);
        Assert.AreEqual(1, again.AnsweredCount);
    }

    [TestMethod]
    public async Task Start_TwiceAtOnce_ChoosesOnce()
    {
        await _ana.StudyForAsync("court");
        var id = (await _ana.CreateExtraAsync(15, "atos")).Id;

        var responses = await Task.WhenAll(_ana.TryStartAsync(id), _ana.TryStartAsync(id));

        Assert.IsTrue(responses.All(response => response.StatusCode == HttpStatusCode.OK));
        Assert.HasCount(3, (await _ana.GetSessionAsync(id)).Questions);
    }

    [TestMethod]
    public async Task Start_OfAnotherWeek_Returns404UnlessItHadStarted()
    {
        await _ana.StudyForAsync("court");
        var forgotten = (await _ana.CreateExtraAsync(15)).Id;
        var started = (await _ana.CreateExtraAsync(15)).Id;
        await _ana.StartAsync(started);
        _ana.MoveTo(Monday.AddDays(7), 8);

        Assert.AreEqual(HttpStatusCode.NotFound, (await _ana.TryStartAsync(forgotten)).StatusCode);
        Assert.AreEqual(HttpStatusCode.OK, (await _ana.TryStartAsync(started)).StatusCode);
    }

    [TestMethod]
    public async Task Get_AfterAnswers_ShowsOnlyTheResultsOfWhatWasAnswered()
    {
        await _ana.StudyForAsync("court");
        var session = await _ana.StartAsync((await _ana.CreateExtraAsync(15, "atos")).Id);
        await _ana.AnswerAsync(session.Questions[1].Question.Id, "E");

        var after = await _ana.GetSessionAsync(session.Id);

        Assert.AreEqual((1, false), (after.AnsweredCount, after.IsCompleted));
        Assert.AreEqual("E", after.Questions[1].Choice);
        Assert.AreEqual(new AnswerResult(IsCorrect: false, "C"), after.Questions[1].Result);
        Assert.IsNull(after.Questions[0].Result);
        Assert.IsNull(after.Questions[2].Result);
    }

    [TestMethod]
    public async Task Answer_LastQuestion_CompletesTheSession()
    {
        await _ana.StudyForAsync("court");
        var session = await _ana.StartAsync((await _ana.CreateExtraAsync(15, "atos")).Id);

        await _ana.AnswerAsync(session.Questions[..2]);
        Assert.IsFalse((await _ana.GetSessionAsync(session.Id)).IsCompleted);
        await _ana.AnswerAsync(session.Questions[2..]);

        Assert.IsTrue((await _ana.GetSessionAsync(session.Id)).IsCompleted);
    }

    [TestMethod]
    public async Task Answer_GivenBeforeTheStart_DoesNotCount()
    {
        await _ana.StudyForAsync("court");
        await _ana.AnswerAsync(await FindQuestionAsync(1));
        _ana.MoveTo(Monday, 9);
        var session = await _ana.StartAsync((await _ana.CreateExtraAsync(15, "atos")).Id);
        CollectionAssert.AreEqual(new[] { "atos 2", "atos 3", "atos 1" }, Statements(session));
        Assert.IsNull(session.Questions[2].Result);

        await _ana.AnswerAsync(session.Questions[..2]);
        Assert.IsFalse((await _ana.GetSessionAsync(session.Id)).IsCompleted);
        await _ana.AnswerAsync(session.Questions[2..]);

        Assert.IsTrue((await _ana.GetSessionAsync(session.Id)).IsCompleted);
    }

    [TestMethod]
    public async Task Answer_TwoLastOnesAtOnce_CompletesTheSession()
    {
        await _ana.StudyForAsync("court");
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var session = await _ana.StartAsync((await _ana.CreateExtraAsync(15, "atos")).Id);
            await _ana.AnswerAsync(session.Questions[..1]);

            await Task.WhenAll(session.Questions[1..].Select(question => _ana.AnswerAsync(question.Question.Id)));

            Assert.IsTrue((await _ana.GetSessionAsync(session.Id)).IsCompleted);
        }
    }

    [TestMethod]
    public async Task Answer_InAMockExam_CompletesTheSession()
    {
        await _ana.StudyForAsync("court");
        var session = await _ana.StartAsync((await _ana.CreateExtraAsync(15, "atos")).Id);
        await _ana.AnswerAsync(session.Questions[..2]);
        await AddRunningMockExamAsync(session.Questions[2].Question.Id);
        var mockExamId = await GetMockExamIdAsync();
        (await _ana.Client.PutAsJsonAsync(
            $"/api/mock-exams/{mockExamId}/questions/1/choice", new { choice = "C" }, Token)).EnsureSuccessStatusCode();
        Assert.IsFalse((await _ana.GetSessionAsync(session.Id)).IsCompleted);

        (await _ana.Client.PutAsync($"/api/mock-exams/{mockExamId}/submission", content: null, Token))
            .EnsureSuccessStatusCode();

        Assert.IsTrue((await _ana.GetSessionAsync(session.Id)).IsCompleted);
    }

    [TestMethod]
    public async Task Answer_OtherPersonsAnswers_DoNotCompleteTheSession()
    {
        await _ana.StudyForAsync("court");
        var session = await _ana.StartAsync((await _ana.CreateExtraAsync(15, "atos")).Id);
        var bia = await SignInAsync(_api, "bia@example.com", Token);
        await bia.StudyForAsync("court");

        await bia.AnswerAsync(session.Questions);

        var after = await _ana.GetSessionAsync(session.Id);
        Assert.AreEqual((0, false), (after.AnsweredCount, after.IsCompleted));
    }

    [TestMethod]
    public async Task Answer_AfterTheExamNoticeChanged_StillFinishesTheSession()
    {
        await _ana.StudyForAsync("court");
        var session = await _ana.StartAsync((await _ana.CreateExtraAsync(15, "atos")).Id);
        await _ana.StopStudyingAsync("court");
        await _ana.AnswerAsync(session.Questions[..1]);
        await _ana.StudyForAsync("agency");

        await _ana.AnswerAsync(session.Questions[1..]);

        Assert.IsTrue((await _ana.GetSessionAsync(session.Id)).IsCompleted);
    }

    [TestMethod]
    public async Task Tutor_QuestionOfASessionWhoseExamNoticeChanged_StillAnswers()
    {
        await _ana.StudyForAsync("court");
        var session = await _ana.StartAsync((await _ana.CreateExtraAsync(15, "atos")).Id);
        await _ana.StopStudyingAsync("court");
        await _ana.StudyForAsync("agency");
        var questionId = session.Questions[0].Question.Id;
        await _ana.AnswerAsync(session.Questions[..1]);

        var response = await _ana.Client.PostAsJsonAsync(
            $"/api/practice/questions/{questionId}/tutor-turns",
            new { message = "Por quê?" },
            Token);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [TestMethod]
    public async Task Answer_QuestionVoidedMeanwhile_IsNotWaitedFor()
    {
        await _ana.StudyForAsync("court");
        var session = await _ana.StartAsync((await _ana.CreateExtraAsync(15, "atos")).Id);
        await using (var db = _api.CreateContext())
        {
            await db.Questions
                .Where(question => question.Id == session.Questions[0].Question.Id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(question => question.IsVoided, true), Token);
        }

        await _ana.AnswerAsync(session.Questions[1..]);

        var after = await _ana.GetSessionAsync(session.Id);
        Assert.IsTrue(after.IsCompleted);
        Assert.HasCount(2, after.Questions);
    }

    [TestMethod]
    public async Task Undo_CompletedByAnswering_StaysOpenUntilFinishedByHand()
    {
        await _ana.StudyForAsync("court");
        var session = await _ana.StartAsync((await _ana.CreateExtraAsync(15, "atos")).Id);
        await _ana.AnswerAsync(session.Questions);
        await _ana.UndoAsync(session.Id);

        await _ana.AnswerAsync(session.Questions);
        Assert.IsFalse((await _ana.GetSessionAsync(session.Id)).IsCompleted);

        await _ana.CompleteAsync(session.Id);
        Assert.IsTrue((await _ana.GetSessionAsync(session.Id)).IsCompleted);
    }

    [TestMethod]
    public async Task Undo_CompletedHalfway_IsNotFinishedByTheLastAnswer()
    {
        await _ana.StudyForAsync("court");
        var session = await _ana.StartAsync((await _ana.CreateExtraAsync(15, "atos")).Id);
        await _ana.AnswerAsync(session.Questions[..1]);
        await _ana.CompleteAsync(session.Id);
        await _ana.UndoAsync(session.Id);

        await _ana.AnswerAsync(session.Questions[1..]);

        Assert.IsFalse((await _ana.GetSessionAsync(session.Id)).IsCompleted);
    }

    [TestMethod]
    public async Task Undo_SessionStillOpen_DoesNotStopItFromFinishing()
    {
        await _ana.StudyForAsync("court");
        var session = await _ana.StartAsync((await _ana.CreateExtraAsync(15, "atos")).Id);
        await _ana.UndoAsync(session.Id);

        await _ana.AnswerAsync(session.Questions);

        Assert.IsTrue((await _ana.GetSessionAsync(session.Id)).IsCompleted);
    }

    [TestMethod]
    public async Task Session_WithoutQuestions_IsDoneOnlyByHand()
    {
        await _ana.StudyForAsync("council");
        var session = await _ana.StartAsync((await _ana.CreateExtraAsync(15, "crimes")).Id);
        await _ana.AnswerAsync(await FindQuestionAsync(1));

        var after = await _ana.GetSessionAsync(session.Id);
        Assert.IsEmpty(after.Questions);
        Assert.AreEqual((15, false), (after.ReadingMinutes, after.IsCompleted));

        await _ana.CompleteAsync(session.Id);
        Assert.IsTrue((await _ana.GetSessionAsync(session.Id)).IsCompleted);
    }

    [TestMethod]
    public async Task Complete_StartedBeforeTheWeekEnded_IsStillAccepted()
    {
        await _ana.StudyForAsync("council");
        var sunday = Monday.AddDays(6);
        _ana.MoveTo(sunday, 23, 50);
        var forgotten = (await _ana.CreateExtraAsync(15, "crimes")).Id;
        var started = (await _ana.CreateExtraAsync(15, "crimes")).Id;
        await _ana.StartAsync(started);
        _ana.MoveTo(sunday.AddDays(1), 0, 5);

        Assert.AreEqual(HttpStatusCode.NotFound, await _ana.CompleteAsync(forgotten));
        Assert.AreEqual(HttpStatusCode.NoContent, await _ana.CompleteAsync(started));
        Assert.IsTrue((await _ana.GetSessionAsync(started)).IsCompleted);
    }

    [TestMethod]
    public async Task Extra_Unfinished_IsNeverMissedNorReplansTheWeek()
    {
        var planned = await _ana.PlanMondayAndWednesdayAsync();
        await _ana.CompleteAsync(planned.Sessions[0].Id);
        await _ana.CompleteAsync(planned.Sessions[1].Id);
        await _ana.StartAsync((await _ana.CreateExtraAsync(15, "sintaxe")).Id);
        await _ana.CreateExtraAsync(15, "sintaxe");
        var plannedAt = await GetPlannedAtAsync();
        Assert.HasCount(5, (await _ana.PlanWeekAsync()).Sessions);
        _ana.MoveTo(Monday.AddDays(1), 8);

        var week = await _ana.PlanWeekAsync();

        Assert.IsNull(week.MissedOn);
        Assert.AreEqual(plannedAt, await GetPlannedAtAsync());
        CollectionAssert.AreEqual(
            planned.Sessions.Select(session => session.Id).ToArray(),
            week.Sessions.Select(session => session.Id).ToArray());
    }

    [TestMethod]
    public async Task Extra_InAWeekThatIsPlannedAgain_IsNotCarriedOver()
    {
        var planned = await _ana.PlanMondayAndWednesdayAsync();
        await _ana.StartAsync((await _ana.CreateExtraAsync(15, "sintaxe")).Id);
        await _ana.CompleteAsync(planned.Sessions[1].Id);
        _ana.MoveTo(Monday.AddDays(1), 8);

        var week = await _ana.PlanWeekAsync();

        Assert.AreEqual(Monday, week.MissedOn);
        Assert.AreEqual("atos", week.Sessions[^1].TopicSlug);
    }

    [TestMethod]
    public async Task Extra_BeforeTheRoutine_StaysWhenTheWeekIsPlanned()
    {
        await _ana.StudyForAsync("court");
        var extra = await _ana.CreateExtraAsync(15, "atos");
        await _ana.AnswerAsync((await _ana.StartAsync(extra.Id)).Questions);

        var week = await _ana.PlanMondayAndWednesdayAsync();

        Assert.HasCount(4, week.Sessions);
        var kept = week.Sessions[0];
        Assert.AreEqual((extra.Id, true, true, true), (kept.Id, kept.IsCompleted, kept.IsStarted, kept.IsExtra));
        CollectionAssert.AreEqual(new[] { "court" }, kept.ExamNoticeSlugs);
    }

    [TestMethod]
    public async Task Replan_KeepsStartedAndExtraSessionsWithTheirQuestions()
    {
        await _ana.PlanMondayAndWednesdayAsync();
        var week = await _ana.PlanWeekAsync();
        var started = await _ana.StartAsync(week.Sessions[1].Id);
        var extra = await _ana.CreateExtraAsync(15, "sintaxe");
        await _ana.SetRoutineAsync(("Friday", "08:00:00", "08:50:00"));

        var after = await _ana.PlanWeekAsync();

        var ids = after.Sessions.Select(session => session.Id).ToList();
        Assert.Contains(started.Id, ids);
        Assert.Contains(extra.Id, ids);
        Assert.DoesNotContain(week.Sessions[0].Id, ids);
        CollectionAssert.AreEqual(Statements(started), Statements(await _ana.GetSessionAsync(started.Id)));
    }

    [TestMethod]
    public async Task Session_OfOnePerson_IsInvisibleToAnother()
    {
        await _ana.StudyForAsync("court");
        var id = (await _ana.CreateExtraAsync(15, "atos")).Id;
        var bia = await SignInAsync(_api, "bia@example.com", Token);
        await bia.StudyForAsync("court");

        var response = await bia.Client.GetAsync($"{SessionsUrl}/{id}", Token);

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        Assert.AreEqual(HttpStatusCode.NotFound, (await bia.TryStartAsync(id)).StatusCode);
        Assert.IsNull((await _ana.GetSessionAsync(id)).StartedAt);
    }

    [TestMethod]
    public async Task Assistant_UnfinishedExtraOfAnotherDay_IsNotCalledMissed()
    {
        await _ana.StudyForAsync("court");
        await _ana.StartAsync((await _ana.CreateExtraAsync(15, "atos")).Id);
        var done = await _ana.StartAsync((await _ana.CreateExtraAsync(15, "atos")).Id);
        await _ana.CompleteAsync(done.Id);
        _ana.MoveTo(Monday.AddDays(1), 8);
        _api.Tutor.ToolCalls = [new("get_study_week")];

        var response = await _ana.Client.PostAsJsonAsync("/api/assistant/turns", new { message = "Como foi?" }, Token);
        await response.Content.ReadAsStringAsync(Token);

        using var week = JsonDocument.Parse(_api.Tutor.ToolResults[^1]);
        var session = Assert.ContainsSingle(week.RootElement.GetProperty("sessions").EnumerateArray().ToList());
        Assert.AreEqual("done", session.GetProperty("status").GetString());
        Assert.AreEqual("Tribunal", session.GetProperty("examNotices")[0].GetString());
    }

    private static string[] Statements(Session session) =>
        [.. session.Questions.Select(question => question.Question.Statement)];

    private async Task AssertRefusedAsync(string reason)
    {
        var response = await _ana.TryCreateAsync(15);

        Assert.AreEqual(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Token);
        Assert.AreEqual(reason, problem.GetProperty("reason").GetString());
    }

    private async Task<Guid> FindQuestionAsync(int number)
    {
        await using var db = _api.CreateContext();
        return await db.Questions
            .Where(question => question.Number == number)
            .Select(question => question.Id)
            .SingleAsync(Token);
    }

    private async Task<DateTimeOffset?> GetPlannedAtAsync()
    {
        await using var db = _api.CreateContext();
        return await db.StudyWeeks.Select(week => week.PlannedAt).SingleAsync(Token);
    }

    private async Task AddRunningMockExamAsync(Guid questionId)
    {
        await using var db = _api.CreateContext();
        db.MockExams.Add(new()
        {
            UserId = await db.Users.Select(user => user.Id).SingleAsync(Token),
            ExamNoticeId = await db.StudyGoals.Select(goal => goal.ExamNoticeId).SingleAsync(Token),
            Kind = Data.Entities.MockExamKind.ShortExam,
            StartedAt = _api.Clock.Now,
            EndsAt = _api.Clock.Now.AddHours(1),
            WrongAnswerPenalty = 0m,
            Questions = [new() { Position = 1, QuestionId = questionId, Points = 1m }],
        });
        await db.SaveChangesAsync(Token);
    }

    private async Task<Guid> GetMockExamIdAsync()
    {
        await using var db = _api.CreateContext();
        return await db.MockExams.Select(mockExam => mockExam.Id).SingleAsync(Token);
    }
}
