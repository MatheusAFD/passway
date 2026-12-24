using System.Globalization;
using System.Text.RegularExpressions;

namespace Passway.Domain.ExamNotices;

internal sealed record NoticeBlock(string Heading, string Text, NoticePart Part);

internal sealed record NoticePositionText(NoticePosition Position, string Text);

internal sealed partial record NoticeSection(
    IReadOnlyList<NoticeBlock> SharedBlocks,
    IReadOnlyList<NoticePositionText> Positions)
{
    private const int WrappedLineLength = 85;

    private const int MaxNameLines = 6;

    private const int SignatureLines = 3;

    private const string PositionPrefix = "CARGO 00: ";

    private const string Continuation =
        @"(?:(?<=[,–-] *|\b(?:E|A|O|OS|DE|DA|DO|DAS|DOS|EM|PARA|COM|CARGOS?) *|\([^)\n]{0,200})\n[^a-z:\n]*)?";

    public static NoticeSection? Find(IReadOnlyList<string> pages)
    {
        if (FindContent(NoticeText.Join(pages)) is not { } content)
        {
            return null;
        }

        var specificHeadings = SpecificPattern().Matches(content).ToList();
        var specific = specificHeadings.FirstOrDefault();
        var allPositions = PositionPattern().Matches(content).ToList();
        var headings = allPositions.Where(position => position.Index > (specific?.Index ?? -1)).ToList();
        if (headings.Count == 0 || !CanTrust(content, allPositions, headings, specificHeadings))
        {
            return null;
        }

        var positions = headings
            .Select((heading, index) => ReadPosition(
                GetNumber(heading), content[(heading.Index + heading.Length)..GetEnd(content, headings, index)]))
            .ToList();
        positions[^1] = positions[^1] with { Text = WithoutEnding(content, positions[^1].Text) };
        if (positions.Exists(found => NoticeSplitter.FindItemStarts(found.Position.Name).Count > 0))
        {
            return null;
        }

        var blocks = SplitCommonBlocks(content[..(specific?.Index ?? headings[0].Index)]);
        if (specific is not null
            && NoticeSplitter.FindContent(content[(specific.Index + specific.Length)..headings[0].Index]) is { } shared)
        {
            blocks.Add(new NoticeBlock(specific.Groups["condition"].Value, shared, NoticePart.Specific));
        }

        return new NoticeSection(blocks, ShareContent(positions));
    }

    private static string? FindContent(string text)
    {
        var titles = TitlePattern().Matches(text).ToList();
        if (titles.Count == 0)
        {
            return null;
        }

        var first = titles.Count - 1;
        while (first > 0
            && NoticeSplitter.HasNumberedSubject(
                text[(titles[first - 1].Index + titles[first - 1].Length)..titles[first].Index]))
        {
            first--;
        }

        return TitlePattern().Replace(text[(titles[first].Index + titles[first].Length)..], string.Empty);
    }

    private static bool CanTrust(
        string content,
        List<Match> allPositions,
        List<Match> headings,
        List<Match> specificHeadings)
    {
        var numbers = headings.Select(GetNumber).ToHashSet();
        return numbers.Count == headings.Count
            && allPositions.TrueForAll(position => numbers.Contains(GetNumber(position)))
            && !CommonPattern().IsMatch(content, headings[0].Index)
            && specificHeadings
                .Where(heading => heading.Index > headings[0].Index)
                .All(heading => IsFollowedByPosition(content, headings, heading));
    }

    private static bool IsFollowedByPosition(string content, List<Match> headings, Match specific)
    {
        var start = specific.Index + specific.Length;
        var next = headings.Find(position => position.Index >= start);
        return next is not null && NoticeSplitter.FindContent(content[start..next.Index]) is null;
    }

    private static int GetNumber(Match position) =>
        int.Parse(position.Groups["number"].Value, CultureInfo.InvariantCulture);

    private static int GetEnd(string text, List<Match> headings, int index) =>
        index + 1 < headings.Count ? headings[index + 1].Index : text.Length;

    private static NoticePositionText ReadPosition(int number, string text)
    {
        var lines = text.Split('\n');
        var name = lines[0].Trim();
        var lastLine = $"{PositionPrefix}{name}";
        var used = 1;
        while (used < Math.Min(lines.Length, MaxNameLines) && ContinuesName(lastLine, lines[used].Trim()))
        {
            lastLine = lines[used].Trim();
            name = $"{name} {lastLine}";
            used++;
        }

        return new NoticePositionText(
            new NoticePosition(number, NoticeText.ToTitle(name)),
            string.Join('\n', lines.Skip(used)));
    }

    private static bool ContinuesName(string line, string next) =>
        next.Length > 0
        && !next.Contains(": 1", StringComparison.Ordinal)
        && !char.IsDigit(next[0])
        && !next.Any(char.IsLower)
        && (next[0] == '(' || line.Length >= WrappedLineLength || ConnectorPattern().IsMatch(line));

    private static List<NoticePositionText> ShareContent(List<NoticePositionText> positions)
    {
        var shared = new List<NoticePositionText>();
        var text = string.Empty;
        foreach (var found in Enumerable.Reverse(positions))
        {
            text = NoticeSplitter.HasText(found.Text) ? found.Text : text;
            if (text.Length > 0)
            {
                shared.Add(found with { Text = text });
            }
        }

        shared.Reverse();
        return shared;
    }

    private static string WithoutEnding(string content, string text)
    {
        var annex = AnnexPattern().Match(text);
        var isEnding = annex.Success
            && AnnexPattern().Matches(content).Count(title => title.Value.Trim() == annex.Value.Trim()) == 1;
        return WithoutSignature(isEnding ? text[..annex.Index] : text);
    }

    private static string WithoutSignature(string text)
    {
        var lines = text.TrimEnd().Split('\n');
        for (var role = lines.Length - 1; role >= Math.Max(lines.Length - SignatureLines, 1); role--)
        {
            if (NamePattern().IsMatch(lines[role - 1]) && RolePattern().IsMatch(lines[role]))
            {
                return string.Join('\n', lines[..(role - 1)]);
            }
        }

        return text;
    }

    private static List<NoticeBlock> SplitCommonBlocks(string text)
    {
        var headings = CommonPattern().Matches(text).ToList();
        if (headings.Count == 0)
        {
            return [new NoticeBlock(string.Empty, text, NoticePart.Common)];
        }

        var blocks = headings.Select((heading, index) => new NoticeBlock(
            heading.Groups["condition"].Value,
            text[(heading.Index + heading.Length)..GetEnd(text, headings, index)],
            NoticePart.Common));
        return NoticeSplitter.FindContent(text[..headings[0].Index]) is { } before
            ? [new NoticeBlock(string.Empty, before, NoticePart.Common), .. blocks]
            : [.. blocks];
    }

    [GeneratedRegex(
        @"^.{0,12}\b(DOS OBJETOS DE AVALIAÇÃO|CONTEÚDO PROGRAMÁTICO|CONTEÚDOS PROGRAMÁTICOS)\b.*$",
        RegexOptions.Multiline)]
    private static partial Regex TitlePattern();

    [GeneratedRegex(
        @"^ *(?:[0-9.]+ )?CONHECIMENTOS ESPECÍFICOS\b(?<condition>.*" + Continuation + ")$",
        RegexOptions.Multiline)]
    private static partial Regex SpecificPattern();

    [GeneratedRegex(
        @"^ *(?:[0-9.]+ )?CONHECIMENTOS (?:BÁSICOS|GERAIS)\b(?<condition>.*" + Continuation + ")$",
        RegexOptions.Multiline)]
    private static partial Regex CommonPattern();

    [GeneratedRegex(
        @"^ *(?:[0-9.]+ )?CONHECIMENTOS (?:BÁSICOS|GERAIS|ESPECÍFICOS)\b[^a-z:\n]*" + Continuation + "$",
        RegexOptions.Multiline)]
    internal static partial Regex PartHeadingPattern();

    [GeneratedRegex(@"^ *CARGO (?<number>[0-9]{1,3}):", RegexOptions.Multiline)]
    private static partial Regex PositionPattern();

    [GeneratedRegex(@"(?:[–-]|\b(?:E|DE|DA|DO|DAS|DOS|EM|PARA|COM))$")]
    private static partial Regex ConnectorPattern();

    [GeneratedRegex(@"^ *ANEXO(?: (?:[IVXLC]+|[0-9]{1,2}|ÚNICO))?(?: *[–-][^\n]*)? *$", RegexOptions.Multiline)]
    private static partial Regex AnnexPattern();

    [GeneratedRegex(@"^ *[A-ZÀ-Ú][A-ZÀ-Ú. ]{9,}$")]
    private static partial Regex NamePattern();

    [GeneratedRegex(
        @"^(?!.*(?::|[0-9][.)]? [A-ZÀ-Ú])).*(?:President|Diretor|Secretári|Reitor|Prefeit|Superintendente|Procurador|Defensor|Ministr|Governador|Comandante|Chefe)")]
    private static partial Regex RolePattern();
}
