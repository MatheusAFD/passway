using System.ComponentModel.DataAnnotations;
using Passway.Api.Practice;
using Passway.Api.Validation;
using Passway.Data.Entities;
using Passway.Domain.StudyPlans;

namespace Passway.Api.StudyPlans;

public sealed record CreateStudySessionRequest(
    [AllowedValues(
        ExtraSessionRules.ShortMinutes,
        ExtraSessionRules.SuggestedMinutes,
        ExtraSessionRules.LongMinutes)] int Minutes,
    [NoControlCharacters] string? TopicSlug = null);

internal sealed record StudySessionQuestionResponse(
    int Position,
    PracticeQuestionResponse Question,
    string? Choice,
    AnswerResultResponse? Result);

internal sealed record StudySessionDetailsResponse(
    Guid Id,
    StudySessionKind Kind,
    DateOnly Date,
    TimeOnly StartsAt,
    TimeOnly EndsAt,
    int Minutes,
    bool IsExtra,
    string? TopicSlug,
    string? TopicName,
    string? SubjectName,
    IReadOnlyList<string> ExamNoticeSlugs,
    IReadOnlyList<SimilarTopicResponse> SimilarTopics,
    DateTimeOffset? StartedAt,
    bool IsCompleted,
    int? ReadingMinutes,
    int AnsweredCount,
    int OutsideTopicCount,
    IReadOnlyList<StudySessionQuestionResponse> Questions);

internal sealed record StudyNowMockExamResponse(Guid Id, string ExamNoticeName, DateTimeOffset EndsAt);

internal sealed record StudyNowSessionResponse(
    Guid Id,
    StudySessionKind Kind,
    DateOnly Date,
    TimeOnly StartsAt,
    TimeOnly EndsAt,
    bool IsExtra);

internal sealed record StudyNowTopicResponse(
    string Slug,
    string Name,
    string SubjectName,
    TopicReason Reason,
    int Answered,
    int Correct);

internal sealed record StudyNowExamNoticeResponse(string Slug, string Name, DateOnly? ExamDate);

internal sealed record StudyNowResponse(
    StudyNowCase Case,
    StudyNowReason Reason,
    StudyNowMockExamResponse? MockExam,
    StudyNowSessionResponse? Session,
    StudyNowTopicResponse? Topic,
    IReadOnlyList<StudyNowExamNoticeResponse> ExamNotices,
    int? SuggestedMinutes);
