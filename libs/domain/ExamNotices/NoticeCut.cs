namespace Passway.Domain.ExamNotices;

public enum NoticePart
{
    Common,
    Specific,
}

public sealed record NoticeItem(string Id, string Text);

public sealed record NoticeSubject(
    string Id,
    string Name,
    NoticePart Part,
    bool IsConditionUnclear,
    IReadOnlyList<NoticeItem> Items);

public sealed record NoticeCut(
    string PositionName,
    IReadOnlyList<NoticeSubject> Subjects,
    IReadOnlyList<string> SkippedSubjects);
