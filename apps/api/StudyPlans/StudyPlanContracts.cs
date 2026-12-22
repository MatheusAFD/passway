using Passway.Api.Practice;
using Passway.Data.Entities;

namespace Passway.Api.StudyPlans;

internal sealed record AvailableTimeRequest(DayOfWeek DayOfWeek, TimeOnly StartsAt, TimeOnly EndsAt);

internal sealed record TimeRestrictionRequest(
    DayOfWeek? DayOfWeek,
    DateOnly? Date,
    TimeOnly? StartsAt,
    TimeOnly? EndsAt);

internal sealed record SetStudyRoutineRequest(
    IReadOnlyList<AvailableTimeRequest> Availability,
    IReadOnlyList<TimeRestrictionRequest> Restrictions);

internal sealed record AvailableTimeResponse(DayOfWeek DayOfWeek, TimeOnly StartsAt, TimeOnly EndsAt);

internal sealed record TimeRestrictionResponse(
    DayOfWeek? DayOfWeek,
    DateOnly? Date,
    TimeOnly? StartsAt,
    TimeOnly? EndsAt);

internal sealed record StudyRoutineResponse(
    IReadOnlyList<AvailableTimeResponse> Availability,
    IReadOnlyList<TimeRestrictionResponse> Restrictions);

/// <param name="PracticeMode">Null when there is nothing left to practise.</param>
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
    PracticeMode? PracticeMode,
    bool IsCompleted);

internal sealed record StudyForecastResponse(
    int FreeMinutes,
    int CoveredTopics,
    int TotalTopics,
    decimal CoveredShare);

/// <param name="MissedOn">The missed day that made the week be reorganized today.</param>
internal sealed record StudyWeekResponse(
    DateOnly StartsOn,
    DateOnly EndsOn,
    DateOnly Today,
    DateOnly ExamDate,
    DateOnly? MissedOn,
    IReadOnlyList<StudySessionResponse> Sessions,
    StudyForecastResponse Forecast);
