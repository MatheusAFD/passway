using System.Globalization;
using System.Text.RegularExpressions;

namespace Passway.Domain.ExamNotices;

internal static partial class NoticeText
{
    private const int AcronymLength = 2;

    private static readonly HashSet<string> SmallWords =
        ["a", "à", "ao", "as", "às", "com", "da", "das", "de", "do", "dos", "e", "em", "na", "no", "o", "os", "ou", "para", "por", "se"];

    public static string Join(IEnumerable<string> pages) =>
        PageNumberPattern().Replace(
            SpacesPattern().Replace(string.Join('\n', pages).ReplaceLineEndings("\n"), " "), string.Empty);

    public static string Cut(string text, int length) =>
        text[..(char.IsHighSurrogate(text[length - 1]) ? length - 1 : length)];

    public static string OnOneLine(string text) => BlankPattern().Replace(text, " ").Trim();

    public static string Normalize(string text) =>
        DashPattern().Replace(OnOneLine(text), "-").ToLowerInvariant();

    public static string ToTitle(string text) =>
        WordPattern().Replace(OnOneLine(text), word => Capitalize(word.Value, isFirst: word.Index == 0));

    private static string Capitalize(string word, bool isFirst)
    {
        var lower = word.ToLowerInvariant();
        if (!isFirst && SmallWords.Contains(lower))
        {
            return lower;
        }

        return lower.Length != AcronymLength && VowelPattern().IsMatch(lower)
            ? CultureInfo.InvariantCulture.TextInfo.ToTitleCase(lower)
            : word;
    }

    [GeneratedRegex(@"[^\S\n]+")]
    private static partial Regex SpacesPattern();

    [GeneratedRegex(@"^ ?[0-9]{1,3} ?$", RegexOptions.Multiline)]
    private static partial Regex PageNumberPattern();

    [GeneratedRegex(@"\s+")]
    private static partial Regex BlankPattern();

    [GeneratedRegex(@"[‐‑‒–—]")]
    private static partial Regex DashPattern();

    [GeneratedRegex(@"\p{L}+")]
    private static partial Regex WordPattern();

    [GeneratedRegex(@"[aeiouáàâãéêíóôõú]")]
    private static partial Regex VowelPattern();
}
