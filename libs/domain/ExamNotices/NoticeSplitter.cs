using System.Globalization;
using System.Text.RegularExpressions;

namespace Passway.Domain.ExamNotices;

internal sealed record SubjectText(string Name, string Condition, string Before, string Body);

internal static partial class NoticeSplitter
{
    private const string Speciality = "Especialidade: ";

    public static bool HasText(string text) => text.Any(char.IsLetter);

    public static bool HasNumberedSubject(string text) => NumberedSubjectPattern().IsMatch(text);

    public static string? FindContent(string text)
    {
        if (NumberedSubjectPattern().Match(text) is { Success: true } numbered)
        {
            return text[numbered.Index..];
        }

        if (FindItemStarts(NoticeText.OnOneLine(text)).Count > 0)
        {
            return text;
        }

        return SubjectPattern().Match(text) is { Success: true } subject ? text[subject.Index..] : null;
    }

    public static List<SubjectText> SplitSubjects(string blockText, string positionName)
    {
        var text = NoticeSection.PartHeadingPattern().Replace(blockText, string.Empty);
        var headings = NumberedSubjectPattern().Matches(text).ToList();
        if (headings.Count == 0)
        {
            headings = SubjectPattern().Matches(text).ToList();
        }

        if (headings.Count == 0)
        {
            return [CreateUnnamed(text, positionName)];
        }

        var before = text[..headings[0].Index];
        var isOwnSubject = FindItemStarts(NoticeText.OnOneLine(before)).Count > 0;
        var subjects = headings.Select((heading, index) => new SubjectText(
            NoticeText.ToTitle(heading.Groups["name"].Value),
            heading.Groups["condition"].Value,
            index == 0 && !isOwnSubject ? before : string.Empty,
            text[(heading.Index + heading.Length)..(index + 1 < headings.Count
                ? headings[index + 1].Index
                : text.Length)]));
        return isOwnSubject ? [CreateUnnamed(before, positionName), .. subjects] : [.. subjects];
    }

    public static SubjectText CreateUnnamed(string text, string positionName)
    {
        var start = positionName.LastIndexOf(Speciality, StringComparison.Ordinal);
        var name = start < 0 ? positionName : positionName[(start + Speciality.Length)..];
        return new SubjectText(name, string.Empty, string.Empty, text);
    }

    public static (string Body, string After) SplitAtNextSubject(string body) =>
        SubjectPattern().Match(body) is { Success: true } next
            ? (body[..next.Index], body[next.Index..])
            : (body, string.Empty);

    public static List<NoticeItem> SplitItems(string subjectId, SubjectText subject)
    {
        var items = new List<NoticeItem>();
        var content = NoticeText.OnOneLine(subject.Body);
        var starts = FindItemStarts(content);
        var beforeFirst = starts.Count == 0 ? string.Empty : content[..starts[0]];
        var unnumbered = NoticeText.OnOneLine($"{subject.Before} {beforeFirst}");
        if (HasText(unnumbered))
        {
            items.Add(new NoticeItem($"{subjectId}.0", unnumbered));
        }

        var texts = starts.Count == 0
            ? SentencePattern().Split(content)
            : starts.Select((start, index) =>
                content[start..(index + 1 < starts.Count ? starts[index + 1] : content.Length)]);
        items.AddRange(texts
            .Select(text => text.Trim())
            .Where(HasText)
            .Select((text, index) => new NoticeItem($"{subjectId}.{index + 1}", text)));
        return items;
    }

    public static List<int> FindItemStarts(string content)
    {
        var starts = new List<int>();
        foreach (Match number in ItemNumberPattern().Matches(content))
        {
            if (number.ValueSpan.TrimEnd(".) ").SequenceEqual(
                (starts.Count + 1).ToString(CultureInfo.InvariantCulture)))
            {
                starts.Add(number.Index);
            }
        }

        return starts;
    }

    [GeneratedRegex(
        @"^ *(?<name>[A-ZÀ-Ú][A-ZÀ-Ú ,/–-]{2,}(?:\n[A-ZÀ-Ú ,/–-]+)?)(?:\s*\((?<condition>[^)]{0,600})\))?\s*:\s+(?=1[.)]? )",
        RegexOptions.Multiline)]
    private static partial Regex NumberedSubjectPattern();

    [GeneratedRegex(
        @"^ *(?<name>[A-ZÀ-Ú][A-ZÀ-Ú ,/–-]{3,}(?:\n[A-ZÀ-Ú ,/–-]+)?)(?:\s*\((?<condition>[^)]{0,600})\))?\s*:\s+(?=\S)",
        RegexOptions.Multiline)]
    private static partial Regex SubjectPattern();

    [GeneratedRegex(@"(?<![0-9.,])(?<!n\.?º )(?<!\barts?\. )\b[0-9]{1,3}[.)]? (?=[A-ZÀ-Ú""“])")]
    private static partial Regex ItemNumberPattern();

    [GeneratedRegex(@"(?<=\.)\s+(?=[A-ZÀ-Ú])")]
    private static partial Regex SentencePattern();
}
