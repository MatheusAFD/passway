using System.Globalization;
using System.Text;

namespace Passway.Domain.ExamNotices;

public static class NoticeAnswerChecker
{
    public const int MaxNameLength = 120;

    public const int MaxDifferenceLength = 160;

    public static IReadOnlyDictionary<string, IReadOnlyList<TopicMatch>> Check(
        NoticeCut cut,
        IEnumerable<NoticeAnswer> answers,
        IReadOnlySet<string> knownTopics)
    {
        ArgumentNullException.ThrowIfNull(cut);
        ArgumentNullException.ThrowIfNull(knownTopics);
        var itemIds = cut.Subjects.SelectMany(subject => subject.Items).Select(item => item.Id).ToHashSet();
        return answers
            .Where(answer => itemIds.Contains(answer.ItemId))
            .Select(answer => (answer.ItemId, Match: Read(answer, knownTopics)))
            .Where(answer => answer.Match is not null)
            .GroupBy(answer => answer.ItemId, answer => answer.Match!)
            .ToDictionary(
                group => group.Key,
                IReadOnlyList<TopicMatch> (group) =>
                    [.. group.DistinctBy(match => match.Kind == TopicMatchKind.Same ? match.Slug : GetNameKey(match.Name!))]);
    }

    public static string GetNameKey(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return string.Concat(NoticeText.Normalize(name)
            .Normalize(NormalizationForm.FormD)
            .Where(letter => CharUnicodeInfo.GetUnicodeCategory(letter) != UnicodeCategory.NonSpacingMark));
    }

    private static TopicMatch? Read(NoticeAnswer answer, IReadOnlySet<string> knownTopics)
    {
        var slug = answer.Slug is { } asked && knownTopics.Contains(asked) ? asked : null;
        var name = Shorten(answer.Name, MaxNameLength);
        var difference = Shorten(answer.Difference, MaxDifferenceLength);
        return answer.Match switch
        {
            "same" when slug is not null => new TopicMatch(TopicMatchKind.Same, slug, null, null),
            "similar" when slug is not null && name is not null && difference is not null =>
                new TopicMatch(TopicMatchKind.Similar, slug, name, difference),
            "same" or "similar" or "new" when name is not null =>
                new TopicMatch(TopicMatchKind.New, null, name, null),
            _ => null,
        };
    }

    private static string? Shorten(string? text, int maxLength) =>
        NoticeText.OnOneLine(text ?? string.Empty) switch
        {
            "" => null,
            { } line when line.Length > maxLength => $"{NoticeText.Cut(line, maxLength - 1)}…",
            { } line => line,
        };
}
