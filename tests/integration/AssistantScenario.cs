using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Passway.Integration.Tests;

public sealed class AssistantScenario(ApiFactory api, HttpClient client, CancellationToken cancellationToken)
{
    public static readonly DateOnly Monday = new(2027, 3, 1);

    public static void MoveTo(ApiFactory api, DateOnly date, int hour) =>
        api.Clock.Now = new DateTimeOffset(date, new TimeOnly(hour, 0), TimeSpan.FromHours(-3)).ToUniversalTime();

    public async Task ChooseAsync(string examNoticeSlug, DateOnly? examDate = null)
    {
        var response = await client.PutAsJsonAsync(
            "/api/study-goal",
            new { examNoticeSlug, examDate },
            cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task StudyAlsoAsync(string examNoticeSlug, DateOnly? examDate = null)
    {
        var response = await client.PutAsJsonAsync(
            $"/api/study-goals/{examNoticeSlug}",
            new { examDate, priority = "Normal" },
            cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task StopStudyingAsync(string examNoticeSlug)
    {
        var response = await client.DeleteAsync($"/api/study-goals/{examNoticeSlug}", cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task<Guid> AnswerAsync(string statement, string choice)
    {
        await using var db = api.CreateContext();
        var questionId = await db.Questions
            .Where(question => question.Statement == statement)
            .Select(question => question.Id)
            .SingleAsync(cancellationToken);
        var response = await client.PostWithKeyAsync(
            IdempotentRequests.AnswersUrl,
            new { questionId, choice },
            cancellationToken);
        response.EnsureSuccessStatusCode();
        return questionId;
    }

    public async Task<Guid> PlanWeekAsync()
    {
        var routine = await client.PutAsJsonAsync(
            "/api/study-plan/routine",
            new
            {
                availability = new[]
                {
                    new { dayOfWeek = "Monday", startsAt = "19:00:00", endsAt = "19:50:00" },
                    new { dayOfWeek = "Tuesday", startsAt = "19:00:00", endsAt = "19:50:00" },
                    new { dayOfWeek = "Wednesday", startsAt = "19:00:00", endsAt = "19:50:00" },
                },
                restrictions = Array.Empty<object>(),
            },
            cancellationToken);
        routine.EnsureSuccessStatusCode();
        var response = await client.PutAsync("/api/study-plan/week", content: null, cancellationToken);
        response.EnsureSuccessStatusCode();
        var week = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        return week.GetProperty("sessions")[0].GetProperty("id").GetGuid();
    }

    public async Task CompleteSessionAsync(Guid id)
    {
        var response = await client.PutAsync(
            $"/api/study-plan/sessions/{id}/completion",
            content: null,
            cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task<Guid> StartMockExamAsync(string? examNoticeSlug = null, int questionCount = 7)
    {
        var response = await client.PostAsJsonAsync(
            "/api/mock-exams",
            new { kind = "ShortExam", questionCount, examNoticeSlug },
            cancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken)).GetProperty("id").GetGuid();
    }

    public async Task SubmitMockExamAsync(Guid id)
    {
        var response = await client.PutAsync($"/api/mock-exams/{id}/submission", content: null, cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}
