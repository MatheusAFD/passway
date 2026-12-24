using System.Net;
using System.Net.Http.Json;
using Passway.Domain.Exams;

namespace Passway.Integration.Tests;

internal sealed class StudyScenario(ApiFactory api, HttpClient client, CancellationToken cancellationToken)
{
    public const string SessionsUrl = "/api/study-plan/sessions";

    public static readonly DateOnly Monday = new(2027, 3, 1);

    public static readonly ExamFile Exam = new(
        "exam",
        "Cebraspe",
        "STM",
        "Técnico",
        2026,
        "https://example.com/p.pdf",
        [],
        [
            .. Questions(from: 1, count: 3, "atos"),
            .. Questions(from: 4, count: 2, "crase"),
            .. Questions(from: 6, count: 10, "sintaxe"),
        ]);

    public HttpClient Client => client;

    public static async Task<StudyScenario> CreateAsync(ApiFactory api, CancellationToken cancellationToken)
    {
        MoveTo(api, Monday, 8);
        await SampleData.LoadAsync(
            api, [SampleData.Court, SampleData.Agency, SampleData.Council], [Exam], cancellationToken);
        return await SignInAsync(api, "ana@example.com", cancellationToken);
    }

    public static async Task<StudyScenario> SignInAsync(
        ApiFactory api, string email, CancellationToken cancellationToken) =>
        new(api, await api.CreateSignedInClientAsync(email, cancellationToken), cancellationToken);

    public void MoveTo(DateOnly date, int hour, int minute = 0) => MoveTo(api, date, hour, minute);

    public async Task StudyForAsync(string slug, DateOnly? examDate = null) =>
        (await client.PutAsJsonAsync($"/api/study-goals/{slug}", new { examDate, priority = "Normal" }, cancellationToken))
            .EnsureSuccessStatusCode();

    public async Task StopStudyingAsync(string slug) =>
        (await client.DeleteAsync($"/api/study-goals/{slug}", cancellationToken)).EnsureSuccessStatusCode();

    public async Task SetRoutineAsync(params (string Day, string StartsAt, string EndsAt)[] times)
    {
        var availability = times.Select(time => new { dayOfWeek = time.Day, startsAt = time.StartsAt, endsAt = time.EndsAt });
        var response = await client.PutAsJsonAsync(
            "/api/study-plan/routine", new { availability, restrictions = Array.Empty<object>() }, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task<Week> PlanWeekAsync()
    {
        var response = await client.PutAsync("/api/study-plan/week", content: null, cancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<Week>(cancellationToken))!;
    }

    public async Task<Week> PlanMondayAndWednesdayAsync()
    {
        await StudyForAsync("court");
        await SetRoutineAsync(("Monday", "19:00:00", "20:30:00"), ("Wednesday", "19:00:00", "19:50:00"));
        return await PlanWeekAsync();
    }

    public Task<HttpResponseMessage> TryCreateAsync(int minutes, string? topicSlug = null, Guid? key = null) =>
        client.PostWithKeyAsync(SessionsUrl, new { minutes, topicSlug }, cancellationToken, key);

    public async Task<Session> CreateExtraAsync(int minutes, string? topicSlug = null)
    {
        var response = await TryCreateAsync(minutes, topicSlug);
        Assert.AreEqual(
            HttpStatusCode.Created, response.StatusCode, await response.Content.ReadAsStringAsync(cancellationToken));
        return (await response.Content.ReadFromJsonAsync<Session>(cancellationToken))!;
    }

    public Task<HttpResponseMessage> TryStartAsync(Guid id) =>
        client.PutAsync($"{SessionsUrl}/{id}/start", content: null, cancellationToken);

    public async Task<Session> StartAsync(Guid id)
    {
        var response = await TryStartAsync(id);
        response.EnsureSuccessStatusCode();
        api.Clock.Now = api.Clock.Now.AddMinutes(1);
        return (await response.Content.ReadFromJsonAsync<Session>(cancellationToken))!;
    }

    public async Task<Session> GetSessionAsync(Guid id) =>
        (await client.GetFromJsonAsync<Session>($"{SessionsUrl}/{id}", cancellationToken))!;

    public async Task<HttpStatusCode> CompleteAsync(Guid id) =>
        (await client.PutAsync($"{SessionsUrl}/{id}/completion", content: null, cancellationToken)).StatusCode;

    public async Task<HttpStatusCode> UndoAsync(Guid id) =>
        (await client.DeleteAsync($"{SessionsUrl}/{id}/completion", cancellationToken)).StatusCode;

    public async Task AnswerAsync(Guid questionId, string choice = "C") =>
        (await client.PostWithKeyAsync(IdempotentRequests.AnswersUrl, new { questionId, choice }, cancellationToken))
            .EnsureSuccessStatusCode();

    public async Task AnswerAsync(IEnumerable<SessionQuestion> questions)
    {
        foreach (var question in questions)
        {
            await AnswerAsync(question.Question.Id);
        }
    }

    private static void MoveTo(ApiFactory api, DateOnly date, int hour, int minute = 0) =>
        api.Clock.Now = new DateTimeOffset(date.ToDateTime(new TimeOnly(hour, minute)), TimeSpan.FromHours(-3))
            .ToUniversalTime();

    private static IEnumerable<QuestionFile> Questions(int from, int count, string topic) =>
        Enumerable.Range(from, count).Select(number => new QuestionFile(
            number,
            QuestionType.TrueFalse,
            Command: "Julgue.",
            Statement: $"{topic} {number}",
            Options: [],
            Answer: "C",
            IsVoided: false,
            Passage: null,
            topic,
            UnusableReason: null));

    public sealed record WeekSession(
        Guid Id,
        DateOnly Date,
        string StartsAt,
        string? TopicSlug,
        bool IsCompleted,
        bool IsStarted,
        bool IsExtra,
        string[] ExamNoticeSlugs,
        int ReadingMinutes,
        int QuestionCount,
        int OutsideTopicCount);

    public sealed record Week(DateOnly? MissedOn, WeekSession[] Sessions);

    public sealed record Question(Guid Id, string Statement, string TopicName);

    public sealed record AnswerResult(bool IsCorrect, string CorrectChoice);

    public sealed record SessionQuestion(int Position, Question Question, string? Choice, AnswerResult? Result);

    public sealed record Session(
        Guid Id,
        string Kind,
        DateOnly Date,
        string StartsAt,
        string EndsAt,
        int Minutes,
        bool IsExtra,
        string? TopicSlug,
        string[] ExamNoticeSlugs,
        DateTimeOffset? StartedAt,
        bool IsCompleted,
        int? ReadingMinutes,
        int AnsweredCount,
        int OutsideTopicCount,
        SessionQuestion[] Questions);
}
