namespace Passway.Domain.Import;

public sealed record CatalogTopic(string Slug, string Name);

public sealed record CatalogSubject(string Slug, string Name, IReadOnlyList<CatalogTopic> Topics);

public sealed record ExamNoticeItemFile(string Text, IReadOnlyList<string> Topics);

public sealed record ExamNoticeSubjectFile(
    string Subject,
    string Name,
    decimal Weight,
    int QuestionCount,
    IReadOnlyList<ExamNoticeItemFile> Items);

public sealed record ExamPartFile(string Name, string Exam, decimal PointsPerQuestion, decimal? MinimumScore);

public sealed record ExamRulesFile(
    int DurationMinutes,
    int? OfficialDurationMinutes,
    decimal WrongAnswerPenalty,
    decimal? MinimumScore,
    IReadOnlyList<ExamPartFile> Parts);

public sealed record ExamNoticeFile(
    string Slug,
    string Name,
    string Organization,
    string Board,
    int Year,
    DateOnly? ExamDate,
    ExamRulesFile Exam,
    IReadOnlyList<ExamNoticeSubjectFile> Subjects);
