using System.Globalization;
using System.Text.RegularExpressions;

namespace Passway.Domain.ExamNotices;

public static partial class NoticeRuleChecker
{
    private const int MaxTextLength = 160;

    private const int MinYear = 2000;

    private const int MaxYear = 2100;

    private const int MaxQuestions = 500;

    private const int MaxMinutes = 1440;

    private const decimal MaxPoints = 1000;

    private static readonly CultureInfo Brazil = CultureInfo.GetCultureInfo("pt-BR");

    public static NoticeRules Check(IReadOnlyList<string> pages, IEnumerable<NoticeFact> facts)
    {
        var known = FindProven(pages, facts);
        return new NoticeRules(
            FindText(NoticeRuleField.Acronym),
            FindText(NoticeRuleField.Organization),
            FindText(NoticeRuleField.Board),
            Find(NoticeRuleField.Year, ReadYear),
            Find(NoticeRuleField.ExamDate, ReadDate),
            Find(NoticeRuleField.DurationMinutes, ReadDuration),
            Find(NoticeRuleField.WrongAnswerPenalty, ReadPoints),
            Find(NoticeRuleField.MinimumScore, ReadPoints),
            Find(NoticeRuleField.CommonQuestionCount, fact => ReadCount(fact, MaxQuestions)),
            Find(NoticeRuleField.SpecificQuestionCount, fact => ReadCount(fact, MaxQuestions)));

        string? FindText(NoticeRuleField field) =>
            known.Where(fact => fact.Field == field).Select(ReadText).FirstOrDefault(value => value is not null);

        T? Find<T>(NoticeRuleField field, Func<NoticeFact, T?> read)
            where T : struct =>
            known.Where(fact => fact.Field == field).Select(read).FirstOrDefault(value => value is not null);
    }

    public static IReadOnlyDictionary<string, NoticeSubjectRules> CheckSubjects(
        IReadOnlyList<string> pages,
        IEnumerable<NoticeFact> facts) =>
        FindProven(pages, facts)
            .Where(fact => fact.SubjectId is not null)
            .GroupBy(fact => fact.SubjectId!)
            .ToDictionary(
                group => group.Key,
                group => new NoticeSubjectRules(
                    group.Where(fact => fact.Field == NoticeRuleField.SubjectQuestionCount)
                        .Select(fact => ReadCount(fact, MaxQuestions))
                        .FirstOrDefault(count => count is not null),
                    group.Where(fact => fact.Field == NoticeRuleField.SubjectWeight)
                        .Select(ReadPoints)
                        .FirstOrDefault(weight => weight > 0)));

    private static List<NoticeFact> FindProven(IReadOnlyList<string> pages, IEnumerable<NoticeFact> facts)
    {
        var text = NoticeText.Normalize(NoticeText.Join(pages));
        return
        [
            .. facts
                .Select(fact => fact with { Excerpt = NoticeText.Normalize(fact.Excerpt) })
                .Where(fact => fact.Excerpt.Length > 0 && text.Contains(fact.Excerpt, StringComparison.Ordinal)),
        ];
    }

    private static string? ReadText(NoticeFact fact)
    {
        var value = NoticeText.OnOneLine(fact.Value);
        return value.Length is > 0 and <= MaxTextLength
            && fact.Excerpt.Contains(NoticeText.Normalize(value), StringComparison.Ordinal)
                ? value
                : null;
    }

    private static int? ReadYear(NoticeFact fact) => ReadCount(fact, MaxYear) is { } year and >= MinYear ? year : null;

    private static int? ReadCount(NoticeFact fact, int max) =>
        int.TryParse(fact.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var count)
        && count > 0
        && count <= max
        && ReadNumbers(fact.Excerpt).Contains(count)
            ? count
            : null;

    private static decimal? ReadPoints(NoticeFact fact) =>
        decimal.TryParse(fact.Value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var points)
        && points <= MaxPoints
        && ReadNumbers(fact.Excerpt).Contains(points)
            ? points
            : null;

    private static DateOnly? ReadDate(NoticeFact fact) =>
        DateOnly.TryParseExact(
            fact.Value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
        && DatePattern().Matches(fact.Excerpt).Any(found => IsSameDate(found, date))
            ? date
            : null;

    private static bool IsSameDate(Match found, DateOnly date) =>
        found.Groups["day"].Value.TrimStart('0') == $"{date.Day}"
        && found.Groups["year"].Value == $"{date.Year}"
        && (found.Groups["month"].Value.TrimStart('0') == $"{date.Month}"
            || found.Groups["month"].Value == Brazil.DateTimeFormat.GetMonthName(date.Month));

    private static int? ReadDuration(NoticeFact fact)
    {
        if (!int.TryParse(fact.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var minutes)
            || minutes is <= 0 or > MaxMinutes)
        {
            return null;
        }

        var excerpt = SpelledNumberPattern().Replace(fact.Excerpt, " ");
        return DurationPattern().Matches(excerpt).Any(found => GetMinutes(found) == minutes) ? minutes : null;
    }

    private static int GetMinutes(Match found) =>
        (ReadGroup(found.Groups["hours"]) * 60) + ReadGroup(found.Groups["minutes"]);

    private static int ReadGroup(Group group) =>
        group.Success ? int.Parse(group.Value, CultureInfo.InvariantCulture) : 0;

    private static HashSet<decimal> ReadNumbers(string excerpt) =>
    [
        .. NumberPattern()
            .Matches(excerpt)
            .Select(number => decimal.TryParse(number.Value, NumberStyles.Number, Brazil, out var value) ? value : -1),
    ];

    [GeneratedRegex(@"[0-9]+(?:\.[0-9]{3})*(?:,[0-9]+)?")]
    private static partial Regex NumberPattern();

    [GeneratedRegex(@"(?<day>[0-9]{1,2})º?(?:/| de )(?<month>[0-9]{1,2}|\p{L}+)(?:/| de )(?<year>[0-9]{4})")]
    private static partial Regex DatePattern();

    [GeneratedRegex(@" ?\([^)]*\) ?")]
    private static partial Regex SpelledNumberPattern();

    [GeneratedRegex(@"(?<hours>[0-9]{1,2}) ?h(?:oras?)?(?:(?: e)? ?(?<minutes>[0-9]{1,2})(?! ?h))?|(?<minutes>[0-9]{1,4}) ?min")]
    private static partial Regex DurationPattern();
}
