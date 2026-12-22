namespace Passway.Api.ExamNotices;

internal sealed record ExamNoticeSummaryResponse(
    string Slug,
    string Name,
    string Organization,
    string Board,
    int Year,
    DateOnly? ExamDate,
    int SubjectCount);

internal sealed record ExamNoticeDetailResponse(
    string Slug,
    string Name,
    string Organization,
    string Board,
    int Year,
    DateOnly? ExamDate,
    IReadOnlyList<ExamNoticeSubjectResponse> Subjects);

internal sealed record ExamNoticeSubjectResponse(
    string Name,
    decimal Weight,
    int QuestionCount,
    decimal ExamShare,
    IReadOnlyList<ExamNoticeItemResponse> Items);

internal sealed record ExamNoticeItemResponse(string Text, IReadOnlyList<TopicResponse> Topics);

internal sealed record TopicResponse(string Slug, string Name);
