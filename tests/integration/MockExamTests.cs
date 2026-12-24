using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Passway.Data.Entities;
using Passway.Domain.Exams;
using Passway.Domain.Import;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class MockExamTests(TestContext testContext)
{
    private const string Url = "/api/mock-exams";
    private const string MissingId = "0195a000-0000-7000-8000-000000000000";

    private static readonly DateTimeOffset Start = new(2027, 3, 1, 12, 0, 0, TimeSpan.Zero);

    private static readonly ExamNoticeFile Agency = SampleData.Agency with
    {
        Exam = new(
            DurationMinutes: 20,
            OfficialDurationMinutes: 40,
            WrongAnswerPenalty: 1m,
            MinimumScore: 4m,
            [
                new("Básicos", "basics", PointsPerQuestion: 1m, MinimumScore: 1m),
                new("Específicos", "specifics", PointsPerQuestion: 2m, MinimumScore: null),
            ]),
    };

    private static readonly ExamFile Basics = Exam(
        "basics",
        "Cebraspe",
        Question(1, "crase") with { Passage = "1" },
        Question(2, "crase") with { Passage = "1" },
        Question(3, "crase") with { IsVoided = true, Answer = null });

    private static readonly ExamFile Specifics = Exam("specifics", "Cebraspe", Question(4, "atos"), Question(5, "atos"));

    private ApiFactory _api = null!;
    private HttpClient _client = null!;

    private CancellationToken Token => testContext.CancellationToken;

    [TestInitialize]
    public async Task StartAsync()
    {
        _api = await ApiFactory.CreateAsync(Token);
        _api.Clock.Now = Start;
        await SampleData.LoadAsync(_api, [SampleData.Court, Agency], [Basics, Specifics], Token);
        _client = await SignInAsync("ana@example.com");
    }

    [TestCleanup]
    public async Task StopAsync() => await _api.DisposeAsync();

    [TestMethod]
    [DataRow("GET", Url)]
    [DataRow("POST", Url)]
    [DataRow("GET", $"{Url}/{MissingId}")]
    [DataRow("DELETE", $"{Url}/{MissingId}")]
    [DataRow("PUT", $"{Url}/{MissingId}/questions/1/choice")]
    [DataRow("DELETE", $"{Url}/{MissingId}/questions/1/choice")]
    [DataRow("PUT", $"{Url}/{MissingId}/submission")]
    [DataRow("GET", $"{Url}/{MissingId}/result")]
    public async Task AnyRoute_WithoutLogin_Returns401(string method, string url)
    {
        Assert.AreEqual(HttpStatusCode.Unauthorized, await SendAsync(_api.CreateBrowser(), method, url));
    }

    [TestMethod]
    [DataRow("GET", "")]
    [DataRow("DELETE", "")]
    [DataRow("PUT", "/questions/1/choice")]
    [DataRow("DELETE", "/questions/1/choice")]
    [DataRow("PUT", "/submission")]
    [DataRow("GET", "/result")]
    public async Task AnyRoute_SomeoneElsesMockExam_Returns404(string method, string path)
    {
        var id = await StartFullAsync();
        var other = await SignInAsync("bia@example.com");

        Assert.AreEqual(HttpStatusCode.NotFound, await SendAsync(other, method, $"{Url}/{id}{path}"));
        Assert.IsNotNull((await GetOptionsAsync()).Open);
    }

    [TestMethod]
    public async Task Options_WithoutExamNotice_Returns409()
    {
        var client = await _api.CreateSignedInClientAsync("bia@example.com", Token);

        Assert.AreEqual(HttpStatusCode.Conflict, (await client.GetAsync(Url, Token)).StatusCode);
        Assert.AreEqual(
            HttpStatusCode.Conflict,
            (await client.PostAsJsonAsync(Url, new { kind = "ShortExam", questionCount = 2 }, Token)).StatusCode);
    }

    [TestMethod]
    public async Task Options_ExamNoticeNotStudied_Returns404()
    {
        Assert.AreEqual(HttpStatusCode.NotFound, await SendAsync(_client, "GET", $"{Url}?examNotice=court"));
        Assert.AreEqual(HttpStatusCode.NotFound, (await PostShortAsync(2, "court")).StatusCode);
    }

    [TestMethod]
    [DataRow("", "court", "Tribunal", "FGV")]
    [DataRow("?examNotice=agency", "agency", "Agência", "Cebraspe")]
    public async Task Options_TwoGoals_FollowTheAskedNoticeOrTheNearestExam(
        string filter, string slug, string name, string board)
    {
        await SaveGoalAsync("court");

        var options = await GetOptionsAsync(filter);

        Assert.AreEqual((slug, name, board), (options.ExamNoticeSlug, options.ExamNoticeName, options.Board));
    }

    [TestMethod]
    public async Task Short_TwoGoals_BelongsToTheAskedNotice()
    {
        await SaveGoalAsync("court");

        var id = await ReadIdAsync(await PostShortAsync(2, "agency"));

        Assert.AreEqual("Agência", (await GetAsync(id)).Name);
    }

    [TestMethod]
    [DataRow("?examNotice=agency", "agency True,council True,school False")]
    [DataRow("?examNotice=council", "council True,agency True,school False")]
    [DataRow("?examNotice=court", "agency True,council True,school False")]
    public async Task Options_SeveralGoals_MarkEveryStudiedNotice(string filter, string expected)
    {
        await LoadFourNoticesAsync();
        await SaveGoalAsync("court");
        await SaveGoalAsync("council");

        var options = await GetOptionsAsync(filter);

        Assert.AreEqual(
            expected,
            string.Join(',', options.FullExams.Select(exam => $"{exam.ExamNoticeSlug} {exam.IsChosen}")));
    }

    [TestMethod]
    public async Task Options_AnotherPersonsGoals_AreNotMarked()
    {
        await LoadFourNoticesAsync();
        await SaveGoalAsync("council");
        _client = await SignInAsync("bia@example.com");

        var options = await GetOptionsAsync();

        Assert.AreEqual(
            "agency",
            Assert.ContainsSingle(options.FullExams.Where(exam => exam.IsChosen)).ExamNoticeSlug);
        Assert.AreEqual(HttpStatusCode.NotFound, (await PostShortAsync(2, "council")).StatusCode);
    }

    [TestMethod]
    [DataRow("agency", "Agência", "Língua Portuguesa", 4)]
    [DataRow("council", "Conselho", "Direito Administrativo", 6)]
    [DataRow(null, "Conselho", "Direito Administrativo", 6)]
    public async Task Short_SeveralGoals_FollowsTheTopicsAndRulesOfItsNotice(
        string? examNotice, string name, string subject, int minutes)
    {
        await LoadFourNoticesAsync();
        await SaveGoalAsync("council");

        var mockExam = await GetAsync(await ReadIdAsync(await PostShortAsync(2, examNotice)));

        Assert.AreEqual((name, minutes * 60), (mockExam.Name, mockExam.SecondsLeft));
        CollectionAssert.AreEqual(
            new[] { subject, subject },
            mockExam.Questions.Select(question => question.SubjectName).ToArray());
    }

    [TestMethod]
    public async Task Short_ExamAlreadyHappened_CanStillBeTaken()
    {
        await LoadFourNoticesAsync();
        await SaveGoalAsync("council");
        _api.Clock.Now = new DateTimeOffset(2027, 9, 13, 12, 0, 0, TimeSpan.Zero);
        _client = await _api.CreateSignedInClientAsync("ana@example.com", Token);

        var id = await ReadIdAsync(await PostShortAsync(2, "council"));

        Assert.AreEqual("Conselho", (await GetAsync(id)).Name);
    }

    [TestMethod]
    public async Task Options_ChosenNoticeWithExam_ShowsRulesAndWhatWasAlreadyAnswered()
    {
        await AnswerInPracticeAsync();

        var options = await GetOptionsAsync();

        Assert.AreEqual(
            new FullExam(
                "agency",
                "Agência",
                IsChosen: true,
                QuestionCount: 5,
                UnusableCount: 0,
                DurationMinutes: 20,
                OfficialDurationMinutes: 40,
                WrongAnswerPenalty: 1m,
                AnsweredCount: 1),
            Assert.ContainsSingle(options.FullExams));
        Assert.IsNull(options.Open);
        Assert.IsEmpty(options.Past);
    }

    [TestMethod]
    public async Task Options_FewerThanThirtyQuestions_OffersAllOfThem()
    {
        var option = Assert.ContainsSingle((await GetOptionsAsync()).ShortExams);

        Assert.AreEqual((2, 4), (option.QuestionCount, option.DurationMinutes));
        Assert.IsEmpty(option.ScarceSubjects);
    }

    [TestMethod]
    public async Task Options_ManyQuestions_OffersThirtyAndSixtyAndNamesScarceSubjects()
    {
        var notice = SampleData.Court with { Board = "Cebraspe" };
        await SampleData.LoadAsync(
            _api,
            [notice, SampleData.Agency],
            [
                Exam("law", "Cebraspe", [.. Enumerable.Range(1, 55).Select(number => Question(number, "atos"))]),
                Exam("language", "Cebraspe", [.. Enumerable.Range(1, 12).Select(number => Question(number, "crase"))]),
                Basics,
                Specifics,
            ],
            Token);
        await ChooseAsync(_client, "court");

        var options = (await GetOptionsAsync()).ShortExams;

        CollectionAssert.AreEqual(new[] { 30, 60 }, options.Select(option => option.QuestionCount).ToArray());
        Assert.IsEmpty(options[0].ScarceSubjects);
        CollectionAssert.AreEqual(new[] { "Português" }, options[1].ScarceSubjects);
        var mockExam = await GetAsync(await StartShortAsync(30));
        CollectionAssert.AreEqual(
            Enumerable.Repeat("Língua Portuguesa", 12).Concat(Enumerable.Repeat("Direito Administrativo", 18)).ToArray(),
            mockExam.Questions.Select(question => question.SubjectName).ToArray());
    }

    [TestMethod]
    public async Task Options_TopicInTwoSubjects_CountsItsQuestionsOnce()
    {
        var notice = Agency with { Subjects = [.. Agency.Subjects, new("direito", "Direito", 3m, 10, [new("Crase", ["crase"])])] };
        await SampleData.LoadAsync(_api, [SampleData.Court, notice], [Basics, Specifics], Token);

        var option = Assert.ContainsSingle((await GetOptionsAsync()).ShortExams);

        Assert.AreEqual(2, option.QuestionCount);
        CollectionAssert.AreEqual(new[] { "Direito" }, option.ScarceSubjects);
        Assert.HasCount(2, (await GetAsync(await StartShortAsync(2))).Questions);
    }

    [TestMethod]
    public async Task Options_NoQuestionsFromTheBoard_OffersNoShortExam()
    {
        await ChooseAsync(_client, "court");

        var options = await GetOptionsAsync();

        Assert.IsEmpty(options.ShortExams);
        Assert.IsFalse(Assert.ContainsSingle(options.FullExams).IsChosen);
        Assert.AreEqual(
            HttpStatusCode.BadRequest,
            (await _client.PostAsJsonAsync(Url, new { kind = "ShortExam", questionCount = 30 }, Token)).StatusCode);
    }

    [TestMethod]
    public async Task Full_Started_KeepsTheOriginalOrderAndHidesTheAnswers()
    {
        var id = await StartFullAsync();
        var json = await _client.GetStringAsync($"{Url}/{id}", Token);
        var mockExam = await GetAsync(id);

        Assert.AreEqual(("Agência", "FullExam", 20 * 60), (mockExam.Name, mockExam.Kind, mockExam.SecondsLeft));
        CollectionAssert.AreEqual(
            new[] { "1:Item 1", "2:Item 2", "3:Item 3", "4:Item 4", "5:Item 5" },
            mockExam.Questions.Select(question => $"{question.Position}:{question.Statement}").ToArray());
        Assert.AreEqual("Texto.", Assert.ContainsSingle(mockExam.Passages).Text);
        Assert.AreEqual(mockExam.Passages[0].Id, mockExam.Questions[1].PassageId);
        Assert.IsNull(mockExam.Questions[2].PassageId);
        Assert.DoesNotContain("correct", json.ToLowerInvariant());
        Assert.DoesNotContain("voided", json.ToLowerInvariant());
    }

    [TestMethod]
    public async Task Start_UnknownFullExam_Returns404()
    {
        var response = await _client.PostAsJsonAsync(Url, new { kind = "FullExam", examNoticeSlug = "court" }, Token);

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public async Task Start_WithOneOpen_Returns409()
    {
        await StartFullAsync();

        var response = await PostFullAsync();

        Assert.AreEqual(HttpStatusCode.Conflict, response.StatusCode);
    }

    [TestMethod]
    public async Task Start_TwoTabsAtOnce_OpensOnlyOne()
    {
        var responses = await Task.WhenAll(PostFullAsync(), PostFullAsync());

        CollectionAssert.AreEquivalent(
            new[] { HttpStatusCode.Created, HttpStatusCode.Conflict },
            responses.Select(response => response.StatusCode).ToArray());
    }

    [TestMethod]
    public async Task Choice_ChangedAndCleared_IsKeptByTheServer()
    {
        var id = await StartFullAsync();
        await ChooseAsync(id, 1, "E");
        await ChooseAsync(id, 1, "C");
        await ChooseAsync(id, 2, "C");
        await _client.DeleteAsync($"{Url}/{id}/questions/2/choice", Token);
        _api.Clock.Now = Start.AddMinutes(5);

        var mockExam = await GetAsync(id);

        Assert.AreEqual(15 * 60, mockExam.SecondsLeft);
        CollectionAssert.AreEqual(
            new[] { "C", null, null, null, null },
            mockExam.Questions.Select(question => question.Choice).ToArray());
    }

    [TestMethod]
    [DataRow(1, "A", HttpStatusCode.BadRequest)]
    [DataRow(9, "C", HttpStatusCode.NotFound)]
    public async Task Choice_Invalid_IsRefused(int position, string choice, HttpStatusCode expected)
    {
        var id = await StartFullAsync();

        Assert.AreEqual(expected, await ChooseAsync(id, position, choice));
    }

    [TestMethod]
    public async Task Choice_AfterTimeIsOver_Returns409()
    {
        var id = await StartFullAsync();
        _api.Clock.Now = Start.AddMinutes(20);

        Assert.AreEqual(HttpStatusCode.Conflict, await ChooseAsync(id, 1, "C"));
        Assert.AreEqual(0, (await GetAsync(id)).SecondsLeft);
    }

    [TestMethod]
    public async Task Submitted_Mock_RefusesEverythingButTheResult()
    {
        var id = await StartFullAsync();
        await SubmitAsync(id);

        Assert.AreEqual(HttpStatusCode.Conflict, await ChooseAsync(id, 1, "C"));
        Assert.AreEqual(HttpStatusCode.Conflict, await SendAsync(_client, "DELETE", $"{Url}/{id}/questions/1/choice"));
        Assert.AreEqual(HttpStatusCode.Conflict, await SendAsync(_client, "GET", $"{Url}/{id}"));
        Assert.AreEqual(HttpStatusCode.Conflict, await SendAsync(_client, "DELETE", $"{Url}/{id}"));
        Assert.AreEqual(HttpStatusCode.OK, await SendAsync(_client, "GET", $"{Url}/{id}/result"));
    }

    [TestMethod]
    public async Task Result_WhileOpen_Returns409()
    {
        var id = await StartFullAsync();

        Assert.AreEqual(HttpStatusCode.Conflict, await SendAsync(_client, "GET", $"{Url}/{id}/result"));
    }

    [TestMethod]
    public async Task Result_FullExam_ScoresByTheNoticeRules()
    {
        var id = await StartFullAsync();
        await ChooseAsync(id, 1, "C");
        await ChooseAsync(id, 2, "E");
        await ChooseAsync(id, 3, "E");
        await ChooseAsync(id, 4, "C");
        _api.Clock.Now = Start.AddMinutes(12);
        await SubmitAsync(id);

        var result = await GetResultAsync(id);

        Assert.AreEqual((3m, 7m, 4m, false), (result.Points, result.MaxPoints, result.MinimumPoints, result.ReachedMinimum));
        Assert.AreEqual((2, 1, 1, 1), (result.Correct, result.Wrong, result.Blank, result.Voided));
        Assert.AreEqual(12, result.MinutesSpent);
        CollectionAssert.AreEqual(
            new Part[]
            {
                new("Básicos", Points: 1m, MaxPoints: 3m, MinimumPoints: 1m),
                new("Específicos", Points: 2m, MaxPoints: 4m, MinimumPoints: null),
            },
            result.Parts);
        CollectionAssert.AreEqual(
            new SubjectResult[]
            {
                new("Língua Portuguesa", Correct: 1, Wrong: 1, Blank: 0, Voided: 1),
                new("Direito Administrativo", Correct: 1, Wrong: 0, Blank: 1, Voided: 0),
            },
            result.Subjects);
        CollectionAssert.AreEqual(
            new[] { "Correct", "Wrong", "Voided", "Correct", "Blank" },
            result.Questions.Select(question => question.Outcome).ToArray());
        Assert.AreEqual("C", result.Questions[1].CorrectChoice);
        var past = Assert.ContainsSingle((await GetOptionsAsync()).Past);
        Assert.AreEqual((id, 5, 3m, 7m), (past.Id, past.QuestionCount, past.Points, past.MaxPoints));
    }

    [TestMethod]
    public async Task Result_TotalReachedButOnePartBelow_DoesNotReachTheMinimum()
    {
        var id = await StartFullAsync();
        await ChooseAsync(id, 1, "E");
        await ChooseAsync(id, 4, "C");
        await ChooseAsync(id, 5, "C");
        await ChooseAsync(id, 2, "C");
        await SubmitAsync(id);
        var above = await GetResultAsync(id);

        var other = await StartFullAsync();
        await ChooseAsync(other, 1, "E");
        await ChooseAsync(other, 4, "C");
        await ChooseAsync(other, 5, "C");
        await SubmitAsync(other);
        var below = await GetResultAsync(other);

        Assert.AreEqual((5m, true), (above.Points, above.ReachedMinimum));
        Assert.AreEqual((4m, false), (below.Points, below.ReachedMinimum));
    }

    [TestMethod]
    public async Task Result_ShortExam_HasNoMinimumAndUsesTheSubjectWeight()
    {
        var id = await StartShortAsync(2);
        await ChooseAsync(id, 1, "C");
        await SubmitAsync(id);

        var result = await GetResultAsync(id);

        Assert.AreEqual((1m, 2m, null, null), (result.Points, result.MaxPoints, result.MinimumPoints, result.ReachedMinimum));
        Assert.IsEmpty(result.Parts);
    }

    [TestMethod]
    public async Task Submit_Twice_AddsAnswersOnceWithTheTimeTheyWereChosen()
    {
        var id = await StartFullAsync();
        _api.Clock.Now = Start.AddMinutes(3);
        await ChooseAsync(id, 1, "C");
        await ChooseAsync(id, 3, "C");
        _api.Clock.Now = Start.AddMinutes(10);

        await SubmitAsync(id);
        await SubmitAsync(id);

        await using var db = _api.CreateContext();
        var answer = await db.Answers.SingleAsync(Token);
        Assert.AreEqual(("C", Start.AddMinutes(3)), (answer.Choice, answer.AnsweredAt));
        var progress = await _client.GetFromJsonAsync<Progress>("/api/practice/progress", Token);
        Assert.AreEqual((1, 1), (progress!.Answered, progress.Correct));
    }

    [TestMethod]
    public async Task Choice_SentAgain_KeepsTheTimeItWasChosen()
    {
        var id = await StartFullAsync();
        _api.Clock.Now = Start.AddMinutes(3);
        await ChooseAsync(id, 1, "C");
        _api.Clock.Now = Start.AddMinutes(5);

        Assert.AreEqual(HttpStatusCode.NoContent, await ChooseAsync(id, 1, "C"));

        await using var db = _api.CreateContext();
        var question = await db.Set<MockExamQuestion>().SingleAsync(question => question.Choice != null, Token);
        Assert.AreEqual(Start.AddMinutes(3), question.ChosenAt);
    }

    [TestMethod]
    public async Task Start_WithAnExpiredOne_SubmitsItAtTheTimeItEnded()
    {
        var id = await StartFullAsync();
        await ChooseAsync(id, 1, "C");
        _api.Clock.Now = Start.AddDays(2);

        var open = (await GetOptionsAsync()).Open;
        Assert.AreEqual((id, 0), (open!.Id, open.SecondsLeft));
        await StartFullAsync();

        Assert.AreEqual(20, (await GetResultAsync(id)).MinutesSpent);
        await using var db = _api.CreateContext();
        Assert.AreEqual(1, await db.Answers.CountAsync(Token));
    }

    [TestMethod]
    public async Task Start_ShortWithAnExpiredOne_DrawsWhatItDidNotAnswer()
    {
        await SampleData.LoadAsync(
            _api,
            [SampleData.Court, Agency],
            [
                Basics,
                Specifics,
                Exam("language", "Cebraspe", [.. Enumerable.Range(1, 58).Select(number => Question(number, "crase"))]),
            ],
            Token);
        var expired = await StartShortAsync(30);
        for (var position = 1; position <= 30; position++)
        {
            await ChooseAsync(expired, position, "C");
        }

        _api.Clock.Now = Start.AddDays(2);
        var next = await StartShortAsync(30);

        await using var db = _api.CreateContext();
        var drawnAgain = await db.MockExams
            .Where(mockExam => mockExam.Id == next)
            .SelectMany(mockExam => mockExam.Questions)
            .CountAsync(question => question.Question.Answers.Count > 0, Token);
        Assert.AreEqual(0, drawnAgain);
    }

    [TestMethod]
    public async Task Discard_OpenOne_LeavesNoTrace()
    {
        var id = await StartFullAsync();
        await ChooseAsync(id, 1, "C");

        Assert.AreEqual(HttpStatusCode.NoContent, await SendAsync(_client, "DELETE", $"{Url}/{id}"));

        var options = await GetOptionsAsync();
        Assert.IsNull(options.Open);
        Assert.IsEmpty(options.Past);
        await using var db = _api.CreateContext();
        Assert.AreEqual(0, await db.Answers.CountAsync(Token));
    }

    [TestMethod]
    public async Task Discard_AfterTimeIsOver_Returns409()
    {
        var id = await StartFullAsync();
        _api.Clock.Now = Start.AddMinutes(20);

        Assert.AreEqual(HttpStatusCode.Conflict, await SendAsync(_client, "DELETE", $"{Url}/{id}"));
    }

    [TestMethod]
    public async Task Choice_AtTheSameTimeAsTheSubmission_IsAnsweredOrRefused()
    {
        var id = await StartFullAsync();

        var choice = ChooseAsync(id, 1, "C");
        await Task.WhenAll(choice, SubmitAsync(id));

        var wasSaved = await choice == HttpStatusCode.NoContent;
        await using var db = _api.CreateContext();
        Assert.AreEqual(wasSaved ? 1 : 0, await db.Answers.CountAsync(Token));
        Assert.AreEqual(wasSaved ? 1 : 0, (await GetResultAsync(id)).Correct);
    }

    [TestMethod]
    public async Task Open_NoticeChangedAndImportedAgain_KeepsTheMockExam()
    {
        var id = await StartFullAsync();
        await ChooseAsync(id, 1, "C");

        await SampleData.LoadAsync(_api, [SampleData.Court, SampleData.Agency], [Basics, Specifics], Token);
        await ChooseAsync(_client, "court");
        await SubmitAsync(id);

        var result = await GetResultAsync(id);
        Assert.AreEqual((2m, 7m), (result.Points, result.MaxPoints));
        Assert.IsEmpty(result.Parts);
    }

    private static QuestionFile Question(int number, string topic) =>
        new(
            number,
            QuestionType.TrueFalse,
            Command: null,
            Statement: $"Item {number}",
            Options: [],
            Answer: "C",
            IsVoided: false,
            Passage: null,
            topic,
            UnusableReason: null);

    private static ExamFile Exam(string slug, string board, params QuestionFile[] questions) =>
        new(slug, board, "STM", "Técnico", 2026, "https://example.com/p.pdf", [new("1", "Texto.")], questions);

    private Task LoadFourNoticesAsync()
    {
        var council = SampleData.Council with
        {
            Board = "Cebraspe",
            Exam = SampleData.Council.Exam with { Parts = [new("Única", "specifics", 1m, MinimumScore: null)] },
        };
        var school = council with { Slug = "school", Name = "Escola" };
        return SampleData.LoadAsync(_api, [SampleData.Court, Agency, council, school], [Basics, Specifics], Token);
    }

    private async Task<HttpClient> SignInAsync(string email)
    {
        var client = await _api.CreateSignedInClientAsync(email, Token);
        await ChooseAsync(client, "agency");
        return client;
    }

    private async Task ChooseAsync(HttpClient client, string slug)
    {
        var response = await client.PutAsJsonAsync("/api/study-goal", new { examNoticeSlug = slug }, Token);
        response.EnsureSuccessStatusCode();
    }

    private async Task SaveGoalAsync(string slug)
    {
        var response = await _client.PutAsJsonAsync(
            $"/api/study-goals/{slug}",
            new { examDate = (DateOnly?)null, priority = "Normal" },
            Token);
        response.EnsureSuccessStatusCode();
    }

    private async Task<HttpStatusCode> ChooseAsync(Guid id, int position, string choice) =>
        (await _client.PutAsJsonAsync($"{Url}/{id}/questions/{position}/choice", new { choice }, Token)).StatusCode;

    private async Task AnswerInPracticeAsync()
    {
        var question = await _client.GetFromJsonAsync<NextQuestion>("/api/practice/questions/next", Token);
        var response = await _client.PostWithKeyAsync(
            IdempotentRequests.AnswersUrl, new { questionId = question!.Id, choice = "C" }, Token);
        response.EnsureSuccessStatusCode();
    }

    private Task<HttpResponseMessage> PostFullAsync() =>
        _client.PostAsJsonAsync(Url, new { kind = "FullExam", examNoticeSlug = "agency" }, Token);

    private async Task<Guid> StartFullAsync() => await ReadIdAsync(await PostFullAsync());

    private Task<HttpResponseMessage> PostShortAsync(int questionCount, string? examNoticeSlug = null) =>
        _client.PostAsJsonAsync(Url, new { kind = "ShortExam", questionCount, examNoticeSlug }, Token);

    private async Task<Guid> StartShortAsync(int questionCount) =>
        await ReadIdAsync(await PostShortAsync(questionCount));

    private async Task<Guid> ReadIdAsync(HttpResponseMessage response)
    {
        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Started>(Token))!.Id;
    }

    private async Task SubmitAsync(Guid id) =>
        Assert.AreEqual(HttpStatusCode.NoContent, await SendAsync(_client, "PUT", $"{Url}/{id}/submission"));

    private async Task<Options> GetOptionsAsync(string filter = "") =>
        (await _client.GetFromJsonAsync<Options>($"{Url}{filter}", Token))!;

    private async Task<Mock> GetAsync(Guid id) => (await _client.GetFromJsonAsync<Mock>($"{Url}/{id}", Token))!;

    private async Task<Result> GetResultAsync(Guid id) =>
        (await _client.GetFromJsonAsync<Result>($"{Url}/{id}/result", Token))!;

    private async Task<HttpStatusCode> SendAsync(HttpClient client, string method, string url)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), url);
        if (url.EndsWith("choice", StringComparison.Ordinal) && method == "PUT")
        {
            request.Content = JsonContent.Create(new { choice = "C" });
        }
        else if (method == "POST")
        {
            request.Content = JsonContent.Create(new { kind = "FullExam", examNoticeSlug = "agency" });
        }

        return (await client.SendAsync(request, Token)).StatusCode;
    }

    private sealed record Started(Guid Id);

    private sealed record NextQuestion(Guid Id);

    private sealed record Progress(int Answered, int Correct);

    private sealed record FullExam(
        string ExamNoticeSlug,
        string Name,
        bool IsChosen,
        int QuestionCount,
        int UnusableCount,
        int DurationMinutes,
        int? OfficialDurationMinutes,
        decimal WrongAnswerPenalty,
        int AnsweredCount);

    private sealed record ShortExam(int QuestionCount, int DurationMinutes, string[] ScarceSubjects);

    private sealed record OpenExam(Guid Id, string Name, string Kind, int QuestionCount, int SecondsLeft);

    private sealed record PastExam(Guid Id, int QuestionCount, decimal Points, decimal MaxPoints);

    private sealed record Options(
        string ExamNoticeSlug,
        string ExamNoticeName,
        string Board,
        FullExam[] FullExams,
        ShortExam[] ShortExams,
        OpenExam? Open,
        PastExam[] Past);

    private sealed record PassageText(Guid Id, string Text);

    private sealed record MockQuestion(int Position, string SubjectName, string Statement, Guid? PassageId, string? Choice);

    private sealed record Mock(
        string Name,
        string Kind,
        int SecondsLeft,
        PassageText[] Passages,
        MockQuestion[] Questions);

    private sealed record Part(string Name, decimal Points, decimal MaxPoints, decimal? MinimumPoints);

    private sealed record SubjectResult(string Name, int Correct, int Wrong, int Blank, int Voided);

    private sealed record ResultQuestion(int Position, string Outcome, string? CorrectChoice);

    private sealed record Result(
        decimal Points,
        decimal MaxPoints,
        decimal? MinimumPoints,
        bool? ReachedMinimum,
        int MinutesSpent,
        int Correct,
        int Wrong,
        int Blank,
        int Voided,
        Part[] Parts,
        SubjectResult[] Subjects,
        ResultQuestion[] Questions);
}
