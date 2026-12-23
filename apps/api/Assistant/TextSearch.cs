using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Passway.Api.Assistant;

internal static partial class TextSearch
{
    public static bool IsAbout(this string name, string wanted)
    {
        var normalizedName = Normalize(name);
        var normalizedWanted = Normalize(wanted);
        return normalizedName.Contains(normalizedWanted, StringComparison.Ordinal)
            || normalizedWanted.Contains(normalizedName, StringComparison.Ordinal);
    }

    public static bool IsSameAs(this string name, string wanted) => Normalize(name) == Normalize(wanted);

    public static string[] GetWords(string? text) =>
        text is null ? [] : [.. WordPattern().Matches(Normalize(text)).Select(word => word.Value).Distinct()];

    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex WordPattern();

    private static string Normalize(string text) => string.Concat(text
        .Trim()
        .ToLowerInvariant()
        .Normalize(NormalizationForm.FormD)
        .Where(letter => CharUnicodeInfo.GetUnicodeCategory(letter) != UnicodeCategory.NonSpacingMark));
}
