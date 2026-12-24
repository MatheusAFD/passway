using Passway.Domain.ExamNotices;

namespace Passway.Api.ExamNoticeUploads;

internal sealed record NoticeComparison(
    IReadOnlyList<NoticeAnswer> Answers,
    IReadOnlyDictionary<string, string> SubjectSlugs,
    IReadOnlyList<NoticeFact> Facts);
