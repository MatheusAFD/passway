using System.ComponentModel.DataAnnotations;
using Passway.Api.Practice;
using Passway.Api.Validation;
using Passway.Data.Entities;
using Passway.Domain.Exams;
using Passway.Domain.MockExams;

namespace Passway.Api.MockExams;

internal sealed record FullExamOptionResponse(
    string ExamNoticeSlug,
    string Name,
    bool IsChosen,
    int QuestionCount,
    int UnusableCount,
    int DurationMinutes,
    int? OfficialDurationMinutes,
    decimal WrongAnswerPenalty,
    int AnsweredCount);

internal sealed record ShortExamOptionResponse(
    int QuestionCount,
    int DurationMinutes,
    IReadOnlyList<string> ScarceSubjects);

internal sealed record OpenMockExamResponse(
    Guid Id,
    string Name,
    MockExamKind Kind,
    int QuestionCount,
    int SecondsLeft);

internal sealed record PastMockExamResponse(
    Guid Id,
    string Name,
    MockExamKind Kind,
    DateTimeOffset StartedAt,
    int QuestionCount,
    decimal Points,
    decimal MaxPoints);

internal sealed record MockExamOptionsResponse(
    string ExamNoticeSlug,
    string ExamNoticeName,
    string Board,
    decimal WrongAnswerPenalty,
    IReadOnlyList<FullExamOptionResponse> FullExams,
    IReadOnlyList<ShortExamOptionResponse> ShortExams,
    OpenMockExamResponse? Open,
    IReadOnlyList<PastMockExamResponse> Past);

public sealed record StartMockExamRequest(
    [EnumDataType(typeof(MockExamKind))] MockExamKind Kind,
    [NoControlCharacters] string? ExamNoticeSlug = null,
    int? QuestionCount = null) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        Kind == MockExamKind.FullExam && ExamNoticeSlug is null
            ? [new ValidationResult("A full exam needs an exam notice.", [nameof(ExamNoticeSlug)])]
            : [];
}

internal sealed record MockExamStartedResponse(Guid Id);

internal sealed record MockExamPassageResponse(Guid Id, string Text);

internal sealed record MockExamQuestionResponse(
    int Position,
    string SubjectName,
    QuestionType Type,
    Guid? PassageId,
    string? Command,
    string Statement,
    IReadOnlyList<PracticeOptionResponse> Options,
    string? Choice);

internal sealed record MockExamResponse(
    Guid Id,
    string Name,
    MockExamKind Kind,
    int SecondsLeft,
    IReadOnlyList<MockExamPassageResponse> Passages,
    IReadOnlyList<MockExamQuestionResponse> Questions);

public sealed record SetMockExamChoiceRequest(string Choice);

internal sealed record MockExamPartResultResponse(
    string Name,
    decimal Points,
    decimal MaxPoints,
    decimal? MinimumPoints);

internal sealed record MockExamSubjectResultResponse(string Name, int Correct, int Wrong, int Blank, int Voided);

internal sealed record MockExamQuestionResultResponse(
    int Position,
    string Board,
    string Organization,
    int Year,
    int Number,
    string SourceUrl,
    string SubjectName,
    string TopicName,
    QuestionType Type,
    Guid? PassageId,
    string? Command,
    string Statement,
    IReadOnlyList<PracticeOptionResponse> Options,
    string? Choice,
    string? CorrectChoice,
    QuestionOutcome Outcome);

internal sealed record MockExamResultResponse(
    Guid Id,
    string Name,
    MockExamKind Kind,
    DateTimeOffset StartedAt,
    int MinutesSpent,
    decimal WrongAnswerPenalty,
    decimal Points,
    decimal MaxPoints,
    decimal? MinimumPoints,
    bool? ReachedMinimum,
    int Correct,
    int Wrong,
    int Blank,
    int Voided,
    IReadOnlyList<MockExamPartResultResponse> Parts,
    IReadOnlyList<MockExamSubjectResultResponse> Subjects,
    IReadOnlyList<MockExamPassageResponse> Passages,
    IReadOnlyList<MockExamQuestionResultResponse> Questions);
