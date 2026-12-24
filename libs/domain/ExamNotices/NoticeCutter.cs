using System.Globalization;
using System.Text.RegularExpressions;

namespace Passway.Domain.ExamNotices;

public static partial class NoticeCutter
{
    private const int WrappedLineLength = 85;

    private const string PositionPrefix = "CARGO 00: ";

    private const char StrayMark = '\u001f';

    private const string Speciality = "Especialidade: ";

    public static IReadOnlyList<NoticePosition> FindPositions(IReadOnlyList<string> pages) =>
        FindSection(pages) is { } section ? [.. section.Positions.Select(found => found.Position)] : [];

    public static NoticeCut? CutPosition(IReadOnlyList<string> pages, int number)
    {
        if (FindSection(pages) is not { } section
            || section.Positions.Find(found => found.Position.Number == number) is not { } chosen)
        {
            return null;
        }

        var blocks = SplitCommonBlocks(section.CommonText)
            .Append(new Block(string.Empty, chosen.Text, NoticePart.Specific));
        return Cut(blocks, chosen.Position.Name, number);
    }

    public static NoticeCut? CutPages(IReadOnlyList<string> pages, string positionName, int firstPage, int lastPage)
    {
        if (firstPage < 1 || lastPage < firstPage || lastPage > pages.Count)
        {
            return null;
        }

        var text = NoticeText.Join(pages.Skip(firstPage - 1).Take(lastPage - firstPage + 1));
        return Cut([new Block(string.Empty, text, NoticePart.Specific)], positionName, number: null);
    }

    private static NoticeCut? Cut(IEnumerable<Block> blocks, string positionName, int? number)
    {
        var subjects = new List<NoticeSubject>();
        var skipped = new List<string>();
        foreach (var block in blocks)
        {
            var blockCondition = NoticeCondition.Read(block.Heading, number);
            foreach (var (name, condition, body) in SplitSubjects(block, positionName))
            {
                var subjectCondition = NoticeCondition.Read(condition, number);
                if (blockCondition == ConditionResult.DoesNotApply || subjectCondition == ConditionResult.DoesNotApply)
                {
                    skipped.Add(name);
                    continue;
                }

                var id = (subjects.Count + 1).ToString(CultureInfo.InvariantCulture);
                var items = SplitItems(id, body);
                if (items.Count > 0)
                {
                    subjects.Add(new NoticeSubject(
                        id,
                        name,
                        block.Part,
                        blockCondition == ConditionResult.Unclear || subjectCondition == ConditionResult.Unclear,
                        items));
                }
            }
        }

        return subjects.Count == 0 ? null : new NoticeCut(positionName, subjects, skipped);
    }

    private static Section? FindSection(IReadOnlyList<string> pages)
    {
        var text = NoticeText.Join(pages);
        if (SectionPattern().Matches(text).LastOrDefault() is not { } heading)
        {
            return null;
        }

        var content = text[(heading.Index + heading.Length)..];
        var specific = SpecificPattern().Match(content);
        var headings = PositionPattern()
            .Matches(content)
            .Where(position => !specific.Success || position.Index > specific.Index)
            .ToList();
        if (headings.Count == 0)
        {
            return null;
        }

        var positions = headings
            .Select((position, index) => ReadPosition(
                int.Parse(position.Groups["number"].Value, CultureInfo.InvariantCulture),
                content[(position.Index + position.Length)..(index + 1 < headings.Count
                    ? headings[index + 1].Index
                    : content.Length)]))
            .DistinctBy(found => found.Position.Number)
            .ToList();
        return new Section(content[..(specific.Success ? specific.Index : headings[0].Index)], positions);
    }

    private static FoundPosition ReadPosition(int number, string text)
    {
        var lines = text.Split('\n');
        var name = lines[0].Trim();
        var lastLine = $"{PositionPrefix}{name}";
        var used = 1;
        while (used < lines.Length && ContinuesName(lastLine, lines[used].Trim()))
        {
            lastLine = lines[used].Trim();
            name = $"{name} {lastLine}";
            used++;
        }

        return new FoundPosition(
            new NoticePosition(number, NoticeText.ToTitle(name)),
            WithoutAnnex(string.Join('\n', lines.Skip(used))));
    }

    private static bool ContinuesName(string line, string next) =>
        next.Length > 0
        && !next.Contains(": 1", StringComparison.Ordinal)
        && !char.IsDigit(next[0])
        && !next.Any(char.IsLower)
        && (next[0] == '(' || line.Length >= WrappedLineLength || ConnectorPattern().IsMatch(line));

    private static string WithoutAnnex(string text)
    {
        var annex = AnnexPattern().Match(text);
        return SignaturePattern().Replace(annex.Success ? text[..annex.Index] : text, string.Empty);
    }

    private static List<Block> SplitCommonBlocks(string text)
    {
        var headings = CommonPattern().Matches(text).ToList();
        return headings.Count == 0
            ? [new Block(string.Empty, text, NoticePart.Common)]
            :
            [
                .. headings.Select((heading, index) => new Block(
                    heading.Groups["condition"].Value,
                    text[(heading.Index + heading.Length)..(index + 1 < headings.Count
                        ? headings[index + 1].Index
                        : text.Length)],
                    NoticePart.Common)),
            ];
    }

    private static IEnumerable<(string Name, string Condition, string Body)> SplitSubjects(
        Block block,
        string positionName)
    {
        var text = PartHeadingPattern().Replace(block.Text, string.Empty);
        var headings = NumberedSubjectPattern().Matches(text).ToList();
        if (headings.Count == 0)
        {
            headings = SubjectPattern().Matches(text).ToList();
        }

        if (headings.Count == 0)
        {
            return [(GetSpeciality(positionName), string.Empty, text)];
        }

        var beforeFirst = text[..headings[0].Index];
        var isOwnSubject = FindItemStarts(NoticeText.OnOneLine(beforeFirst)).Count > 0;
        var hasStrayText = !isOwnSubject && !string.IsNullOrWhiteSpace(beforeFirst);
        var subjects = headings.Select((heading, index) =>
        {
            var body = text[(heading.Index + heading.Length)..(index + 1 < headings.Count
                ? headings[index + 1].Index
                : text.Length)];
            return (
                NoticeText.ToTitle(heading.Groups["name"].Value),
                heading.Groups["condition"].Value,
                index == 0 && hasStrayText ? $"{beforeFirst}{StrayMark}{body}" : body);
        });
        return isOwnSubject
            ? subjects.Prepend((GetSpeciality(positionName), string.Empty, beforeFirst))
            : subjects;
    }

    private static List<NoticeItem> SplitItems(string subjectId, string body)
    {
        var items = new List<NoticeItem>();
        var stray = body.Split(StrayMark);
        var content = NoticeText.OnOneLine(stray[^1]);
        var starts = FindItemStarts(content);
        var beforeFirst = starts.Count == 0 ? string.Empty : content[..starts[0]];
        var unnumbered = NoticeText.OnOneLine(stray.Length > 1 ? $"{stray[0]} {beforeFirst}" : beforeFirst);
        if (unnumbered.Length > 0)
        {
            items.Add(new NoticeItem($"{subjectId}.0", unnumbered));
        }

        var texts = starts.Count == 0
            ? SentencePattern().Split(content)
            : starts.Select((start, index) =>
                content[start..(index + 1 < starts.Count ? starts[index + 1] : content.Length)]);
        items.AddRange(texts
            .Select(text => text.Trim())
            .Where(text => text.Any(char.IsLetter))
            .Select((text, index) => new NoticeItem($"{subjectId}.{index + 1}", text)));
        return items;
    }

    private static List<int> FindItemStarts(string content)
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

    private static string GetSpeciality(string positionName)
    {
        var start = positionName.LastIndexOf(Speciality, StringComparison.Ordinal);
        return start < 0 ? positionName : positionName[(start + Speciality.Length)..];
    }

    [GeneratedRegex(
        @"^.{0,12}\b(DOS OBJETOS DE AVALIAÇÃO|CONTEÚDO PROGRAMÁTICO|CONTEÚDOS PROGRAMÁTICOS)\b.*$",
        RegexOptions.Multiline)]
    private static partial Regex SectionPattern();

    [GeneratedRegex(@"^ *(?:[\d.]+ )?CONHECIMENTOS ESPECÍFICOS\b.*$", RegexOptions.Multiline)]
    private static partial Regex SpecificPattern();

    [GeneratedRegex(
        @"^ *(?:[\d.]+ )?CONHECIMENTOS (?:BÁSICOS|GERAIS)\b(?<condition>.*)$",
        RegexOptions.Multiline)]
    private static partial Regex CommonPattern();

    [GeneratedRegex(
        @"^ *(?:[\d.]+ )?CONHECIMENTOS (?:BÁSICOS|GERAIS|ESPECÍFICOS)\b[^a-z:]*$",
        RegexOptions.Multiline)]
    private static partial Regex PartHeadingPattern();

    [GeneratedRegex(@"^ *CARGO (?<number>\d{1,3}):", RegexOptions.Multiline)]
    private static partial Regex PositionPattern();

    [GeneratedRegex(@"(?:[–-]|\b(?:E|DE|DA|DO|DAS|DOS|EM|PARA|COM))$")]
    private static partial Regex ConnectorPattern();

    [GeneratedRegex(@"^ *ANEXO\b.*$", RegexOptions.Multiline)]
    private static partial Regex AnnexPattern();

    [GeneratedRegex(
        @"\n *[A-ZÀ-Ú][A-ZÀ-Ú. ]{9,}\n[^\n]*(?:President|Diretor|Secretári|Reitor|Prefeit|Superintendente|Procurador|Defensor|Ministr|Governador|Comandante|Chefe)[^\n]*(?:\n[^\n]{0,80}){0,2}\s*$")]
    private static partial Regex SignaturePattern();

    [GeneratedRegex(
        @"^ *(?<name>[A-ZÀ-Ú][A-ZÀ-Ú ,/–-]{2,}(?:\n[A-ZÀ-Ú ,/–-]+)?)(?:\s*\((?<condition>[^)]*)\))?\s*:\s+(?=1[.)]? )",
        RegexOptions.Multiline)]
    private static partial Regex NumberedSubjectPattern();

    [GeneratedRegex(
        @"^ *(?<name>[A-ZÀ-Ú][A-ZÀ-Ú ,/–-]{3,}(?:\n[A-ZÀ-Ú ,/–-]+)?)(?:\s*\((?<condition>[^)]*)\))?\s*:\s+(?=\S)",
        RegexOptions.Multiline)]
    private static partial Regex SubjectPattern();

    [GeneratedRegex(@"(?<![\d.,])(?<!n\.?º )(?<!\barts?\. )\b\d{1,3}[.)]? (?=[A-ZÀ-Ú""“])")]
    private static partial Regex ItemNumberPattern();

    [GeneratedRegex(@"(?<=\.)\s+(?=[A-ZÀ-Ú])")]
    private static partial Regex SentencePattern();

    private sealed record Section(string CommonText, List<FoundPosition> Positions);

    private sealed record FoundPosition(NoticePosition Position, string Text);

    private sealed record Block(string Heading, string Text, NoticePart Part);
}
