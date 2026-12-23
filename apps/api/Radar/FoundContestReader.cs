using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Passway.Api.Assistant;
using Passway.Data.Entities;

namespace Passway.Api.Radar;

internal static partial class FoundContestReader
{
    private const int MaxNameLength = 160;

    private const int MaxDetailLength = 80;

    private const int MaxUrlLength = 500;

    public static IReadOnlyList<FoundContest>? Read(
        string reply,
        IEnumerable<string> foundPages,
        ContestRegion searchedRegion,
        DateOnly today)
    {
        if (ParseContests(reply) is not { } contests)
        {
            return null;
        }

        var pages = foundPages.Select(ReadPage).OfType<Uri>().Select(GetAddress).ToHashSet(StringComparer.Ordinal);
        return
        [
            .. contests
                .Select(contest => ReadContest(contest, pages, searchedRegion))
                .OfType<FoundContest>()
                .Where(contest => contest.RegistrationEndsOn is not { } endsOn || endsOn >= today)
                .DistinctBy(contest => string.Join(' ', TextSearch.GetWords($"{contest.Organization} {contest.Name}"))),
        ];
    }

    private static List<JsonElement>? ParseContests(string reply)
    {
        var start = reply.IndexOf('{', StringComparison.Ordinal);
        var end = reply.LastIndexOf('}');
        if (start < 0 || end < start)
        {
            return null;
        }

        try
        {
            var json = JsonElement.Parse(reply[start..(end + 1)]);
            return json.TryGetProperty("contests", out var contests) && contests.ValueKind == JsonValueKind.Array
                ? [.. contests.EnumerateArray().Where(contest => contest.ValueKind == JsonValueKind.Object)]
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static FoundContest? ReadContest(
        JsonElement contest,
        HashSet<string> pages,
        ContestRegion searchedRegion)
    {
        var name = GetText(contest, "name", MaxNameLength);
        var organization = GetText(contest, "organization", MaxNameLength);
        var source = ReadPage(GetText(contest, "sourceUrl", MaxUrlLength));
        var region = ContestNames.Read<ContestRegion>(GetText(contest, "region", MaxDetailLength)) ?? searchedRegion;
        if (name is null
            || organization is null
            || ContestNames.Read<ContestStatus>(GetText(contest, "status", MaxDetailLength)) is not { } status
            || source is null
            || !pages.Contains(GetAddress(source))
            || !IsWanted(region, searchedRegion))
        {
            return null;
        }

        return new FoundContest(
            name,
            organization,
            region,
            status,
            GetText(contest, "board", MaxDetailLength),
            ReadDate(contest, "registrationEndsOn"),
            ReadCount(contest, "vacancies"),
            GetText(contest, "salary", MaxDetailLength),
            source.AbsoluteUri);
    }

    private static bool IsWanted(ContestRegion region, ContestRegion searchedRegion) =>
        searchedRegion == ContestRegion.BR || region == ContestRegion.BR || region == searchedRegion;

    private static Uri? ReadPage(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var page)
        && (page.Scheme == Uri.UriSchemeHttps || page.Scheme == Uri.UriSchemeHttp)
        && page.UserInfo.Length == 0
            ? page
            : null;

    private static string GetAddress(Uri page) => page.GetLeftPart(UriPartial.Query).TrimEnd('/');

    private static string? GetText(JsonElement contest, string name, int maxLength)
    {
        if (!contest.TryGetProperty(name, out var value) || ReadString(value) is not { } content)
        {
            return null;
        }

        var text = BlankPattern().Replace(content, " ").Trim();
        return text.Length switch
        {
            0 => null,
            _ when text.Length > maxLength => $"{text[..(maxLength - 1)].TrimEnd()}…",
            _ => text,
        };
    }

    private static string? ReadString(JsonElement value)
    {
        try
        {
            return value.ValueKind == JsonValueKind.String ? value.GetString() : null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    private static DateOnly? ReadDate(JsonElement contest, string name) =>
        DateOnly.TryParseExact(
            GetText(contest, name, MaxDetailLength),
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var date)
            ? date
            : null;

    private static int? ReadCount(JsonElement contest, string name) =>
        contest.TryGetProperty(name, out var value)
        && value.ValueKind == JsonValueKind.Number
        && value.TryGetInt32(out var count)
        && count > 0
            ? count
            : null;

    [GeneratedRegex(@"[\s\p{C}]+")]
    private static partial Regex BlankPattern();
}
