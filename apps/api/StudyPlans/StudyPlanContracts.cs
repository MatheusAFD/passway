using Passway.Api.Practice;
using Passway.Api.Validation;
using Passway.Data.Entities;

namespace Passway.Api.StudyPlans;

public sealed record AvailableTimeRequest(DayOfWeek DayOfWeek, TimeOnly StartsAt, TimeOnly EndsAt);

public sealed record TimeRestrictionRequest(
    DayOfWeek? DayOfWeek,
    DateOnly? Date,
    TimeOnly? StartsAt,
    TimeOnly? EndsAt);

public sealed record SetStudyRoutineRequest(
    [NoNullItems] IReadOnlyList<AvailableTimeRequest> Availability,
    [NoNullItems] IReadOnlyList<TimeRestrictionRequest> Restrictions);

internal sealed record AvailableTimeResponse(DayOfWeek DayOfWeek, TimeOnly StartsAt, TimeOnly EndsAt);

internal sealed record TimeRestrictionResponse(
    DayOfWeek? DayOfWeek,
    DateOnly? Date,
    TimeOnly? StartsAt,
    TimeOnly? EndsAt);

internal sealed record StudyRoutineResponse(
    IReadOnlyList<AvailableTimeResponse> Availability,
    IReadOnlyList<TimeRestrictionResponse> Restrictions);

internal sealed record SimilarTopicResponse(
    string TopicName,
    string? Difference,
    IReadOnlyList<string> ExamNoticeSlugs);

internal sealed record StudySessionResponse(
    Guid Id,
    DateOnly Date,
    TimeOnly StartsAt,
    TimeOnly EndsAt,
    StudySessionKind Kind,
    string? TopicSlug,
    string? TopicName,
    string? SubjectName,
    int ReadingMinutes,
    int QuestionCount,
    int OutsideTopicCount,
    PracticeMode? PracticeMode,
    bool IsCompleted,
    IReadOnlyList<string> ExamNoticeSlugs,
    IReadOnlyList<SimilarTopicResponse> SimilarTopics,
    bool IsStarted,
    bool IsExtra);

internal sealed record StudyForecastResponse(
    int FreeMinutes,
    int CoveredTopics,
    int TotalTopics,
    decimal CoveredShare);

internal sealed record StudyWeekExamNoticeResponse(
    string Slug,
    string Name,
    DateOnly? ExamDate,
    StudyForecastResponse? Forecast);

internal sealed record StudyWeekResponse(
    DateOnly StartsOn,
    DateOnly EndsOn,
    DateOnly Today,
    DateOnly? ExamDate,
    DateOnly? MissedOn,
    IReadOnlyList<DateOnly> DaysOff,
    IReadOnlyList<StudySessionResponse> Sessions,
    StudyForecastResponse? Forecast,
    IReadOnlyList<StudyWeekExamNoticeResponse> ExamNotices);
