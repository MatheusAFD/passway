using System.Text.RegularExpressions;

namespace Passway.Domain.ExamNotices;

public static partial class NoticeRuleText
{
    public const int MaxLength = 16_000;

    private const int OpeningLines = 25;

    private const int LinesBefore = 2;

    private const int LinesAfter = 10;

    public static string Find(IReadOnlyList<string> pages)
    {
        var lines = NoticeText.Join(pages)
            .Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var chosen = new SortedSet<int>(Enumerable.Range(0, Math.Min(OpeningLines, lines.Length)));
        for (var index = 0; index < lines.Length; index++)
        {
            if (RulePattern().IsMatch(lines[index]))
            {
                var first = Math.Max(index - LinesBefore, 0);
                var last = Math.Min(index + LinesAfter, lines.Length - 1);
                chosen.UnionWith(Enumerable.Range(first, last - first + 1));
            }
        }

        var text = string.Join('\n', chosen.Select(index => lines[index]));
        return text.Length <= MaxLength ? text : NoticeText.Cut(text, MaxLength);
    }

    [GeneratedRegex(
        @"prova/tipo|número de (?:itens|quest)|duração de [0-9]|pontos? negativo|nota inferior|pontuação mínima|aplicação das provas|executado pel",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RulePattern();
}
