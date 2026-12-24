namespace Passway.Domain.ExamNotices;

public enum NoticeRuleField
{
    Acronym,
    Organization,
    Board,
    Year,
    ExamDate,
    DurationMinutes,
    WrongAnswerPenalty,
    MinimumScore,
    CommonQuestionCount,
    SpecificQuestionCount,
    SubjectQuestionCount,
    SubjectWeight,
}

public sealed record NoticeFact(NoticeRuleField Field, string Value, string Excerpt, string? SubjectId = null);

public sealed record NoticeRules(
    string? Acronym,
    string? Organization,
    string? Board,
    int? Year,
    DateOnly? ExamDate,
    int? DurationMinutes,
    decimal? WrongAnswerPenalty,
    decimal? MinimumScore,
    int? CommonQuestionCount,
    int? SpecificQuestionCount)
{
    public static NoticeRules Empty { get; } = new(null, null, null, null, null, null, null, null, null, null);
}

public sealed record NoticeSubjectRules(int? QuestionCount, decimal? Weight);
