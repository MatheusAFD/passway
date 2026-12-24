using System.Globalization;
using System.Text.RegularExpressions;

namespace Passway.Domain.ExamNotices;

internal enum ConditionResult
{
    Applies,
    DoesNotApply,
    Unclear,
}

internal static partial class NoticeCondition
{
    public static ConditionResult Read(string condition, int? position)
    {
        var text = NoticeText.OnOneLine(condition).ToUpperInvariant();
        var isOnly = OnlyPattern().IsMatch(text);
        if (isOnly
            && text.Contains("DISCURSIVA", StringComparison.Ordinal)
            && !text.Contains("OBJETIVA", StringComparison.Ordinal))
        {
            return ConditionResult.DoesNotApply;
        }

        var isException = ExceptPattern().IsMatch(text);
        var positions = ReadPositions(text);
        if (positions.Count == 0)
        {
            return isOnly || isException || LevelPattern().IsMatch(text)
                ? ConditionResult.Unclear
                : ConditionResult.Applies;
        }

        if (position is not { } number || (isOnly && isException) || HasUnreadNumber(text))
        {
            return ConditionResult.Unclear;
        }

        return positions.Contains(number) != isException ? ConditionResult.Applies : ConditionResult.DoesNotApply;
    }

    private static bool HasUnreadNumber(string text) =>
        PositionsPattern().Replace(text, string.Empty).Any(char.IsDigit);

    private static HashSet<int> ReadPositions(string text)
    {
        var positions = new HashSet<int>();
        foreach (var list in PositionsPattern().Matches(text).Select(match => match.Groups["list"].Value))
        {
            foreach (Match match in RangePattern().Matches(list))
            {
                var first = int.Parse(match.Groups["first"].Value, CultureInfo.InvariantCulture);
                var last = match.Groups["last"].Success
                    ? int.Parse(match.Groups["last"].Value, CultureInfo.InvariantCulture)
                    : first;
                positions.UnionWith(Enumerable.Range(first, Math.Max(last - first, 0) + 1));
            }
        }

        return positions;
    }

    [GeneratedRegex(@"\b(APENAS|SOMENTE|EXCLUSIVAMENTE)\b")]
    private static partial Regex OnlyPattern();

    [GeneratedRegex(@"\b(EXCETO|SALVO)\b")]
    private static partial Regex ExceptPattern();

    [GeneratedRegex(@"\bNÍVEL\b")]
    private static partial Regex LevelPattern();

    [GeneratedRegex(@"\bCARGOS? (?:DE )?(?<list>[0-9]{1,3}(?: ?(?:, ?E\b|,|\bE\b|\b(?:AO?|À)\b) ?[0-9]{1,3}\b)*)")]
    private static partial Regex PositionsPattern();

    [GeneratedRegex(@"(?<first>[0-9]{1,3})(?: (?:AO?|À) (?<last>[0-9]{1,3}))?")]
    private static partial Regex RangePattern();
}
