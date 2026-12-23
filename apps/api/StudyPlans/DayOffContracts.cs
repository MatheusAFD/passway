using Passway.Data.Entities;

namespace Passway.Api.StudyPlans;

internal sealed record DayOffSessionResponse(
    DateOnly Date,
    TimeOnly StartsAt,
    TimeOnly EndsAt,
    StudySessionKind Kind,
    string? TopicSlug,
    string? TopicName,
    string? SubjectName,
    bool IsStarted,
    bool IsCompleted,
    bool IsExtra);

internal sealed record DayOffTopicResponse(string Slug, string Name, string SubjectName);

internal sealed record DayOffPreviewResponse(
    DateOnly Date,
    IReadOnlyList<DayOffSessionResponse> Now,
    IReadOnlyList<DayOffSessionResponse> After,
    IReadOnlyList<DayOffTopicResponse> DroppedTopics);
