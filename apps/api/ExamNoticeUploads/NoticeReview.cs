namespace Passway.Api.ExamNoticeUploads;

internal sealed record NoticeReview(
    Guid Id,
    string PositionName,
    NoticeReviewRulesResponse Rules,
    IReadOnlyList<NoticeReviewSubjectResponse> Subjects,
    IReadOnlyList<string> SkippedSubjects,
    IReadOnlyDictionary<string, string> SubjectSlugs);
