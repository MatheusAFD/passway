using System.ComponentModel.DataAnnotations;
using Passway.Api.Validation;
using Passway.Domain.ExamNotices;

namespace Passway.Api.ExamNoticeUploads;

public sealed record AnalyzeExamNoticeRequest(
    [Range(1, 999)] int? PositionNumber = null,
    [StringLength(160, MinimumLength = 2), NoControlCharacters] string? PositionName = null,
    [Range(1, NoticePdfReader.MaxPages)] int? FirstPage = null,
    [Range(1, NoticePdfReader.MaxPages)] int? LastPage = null);

public sealed record ConfirmExamNoticeRequest(
    Guid ReviewId,
    ConfirmedRulesRequest Rules,
    [Length(1, 200), NoNullItems] IReadOnlyList<ConfirmedSubjectRequest> Subjects);

public sealed record ConfirmedRulesRequest(
    [StringLength(ConfirmedRulesRequest.MaxNameLength, MinimumLength = 2), NoControlCharacters, NotBlank] string Name,
    [StringLength(160, MinimumLength = 2), NoControlCharacters, NotBlank] string Organization,
    [StringLength(80, MinimumLength = 2), NoControlCharacters, NotBlank] string Board,
    [Range(2000, 2100)] int Year,
    DateOnly? ExamDate,
    [Range(1, 1440)] int DurationMinutes,
    [Range(1, 1440)] int? OfficialDurationMinutes,
    [Range(0, 100)] decimal WrongAnswerPenalty,
    [Range(0, 1000)] decimal? MinimumScore)
{
    internal const int MaxNameLength = 160;
}

public sealed record ConfirmedSubjectRequest(
    [StringLength(20, MinimumLength = 1)] string Id,
    [Range(0, 500)] int QuestionCount,
    bool IsQuestionCountEstimated,
    [Range(0.01, 100)] decimal Weight,
    [Length(1, 1000), NoNullItems] IReadOnlyList<ConfirmedItemRequest> Items);

public sealed record ConfirmedItemRequest(
    [StringLength(20, MinimumLength = 1)] string Id,
    bool IsNotContent,
    [MaxLength(50), NoNullItems] IReadOnlyList<ConfirmedTopicRequest> Topics);

public sealed record ConfirmedTopicRequest(
    [EnumDataType(typeof(TopicMatchKind))] TopicMatchKind Match,
    [StringLength(200)] string? Slug = null,
    [StringLength(NoticeAnswerChecker.MaxNameLength), NoControlCharacters] string? Name = null);

internal sealed record ExamNoticeDraftResponse(
    int PageCount,
    IReadOnlyList<NoticePositionResponse> Positions,
    NoticeReviewResponse? Review);

internal sealed record NoticePositionResponse(int Number, string Name);

internal sealed record NoticeReviewResponse(
    Guid Id,
    string PositionName,
    NoticeReviewRulesResponse Rules,
    IReadOnlyList<NoticeReviewSubjectResponse> Subjects,
    IReadOnlyList<SkippedSubjectResponse> SkippedSubjects,
    IReadOnlyList<KnownTopicResponse> KnownTopics);

internal sealed record SkippedSubjectResponse(string Name, string Text);

internal sealed record NoticeReviewRulesResponse(
    string? Name,
    string? Organization,
    string? Board,
    int? Year,
    DateOnly? ExamDate,
    int? DurationMinutes,
    decimal? WrongAnswerPenalty,
    decimal? MinimumScore);

internal sealed record NoticeReviewSubjectResponse(
    string Id,
    string Name,
    bool IsConditionUnclear,
    int? QuestionCount,
    bool IsQuestionCountEstimated,
    decimal Weight,
    IReadOnlyList<NoticeReviewItemResponse> Items);

internal sealed record NoticeReviewItemResponse(
    string Id,
    string Text,
    IReadOnlyList<NoticeReviewTopicResponse> Topics);

internal sealed record NoticeReviewTopicResponse(
    TopicMatchKind Match,
    string? Slug,
    string? Name,
    string? Difference);

internal sealed record KnownTopicResponse(
    string Slug,
    string Name,
    string SubjectName,
    string? ExamNoticeName,
    string? Text);

internal sealed record AddedExamNoticeResponse(string Slug, bool IsStudying);
