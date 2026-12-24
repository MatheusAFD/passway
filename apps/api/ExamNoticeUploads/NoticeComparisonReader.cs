using System.Text.Json;
using Passway.Domain.ExamNotices;

namespace Passway.Api.ExamNoticeUploads;

internal static class NoticeComparisonReader
{
    public static NoticeComparison? Read(string reply)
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
            var answers = GetObjects(json, "items").SelectMany(ReadAnswers).ToList();
            return answers.Count == 0
                ? null
                : new NoticeComparison(answers, ReadSubjects(json), [.. GetObjects(json, "facts").SelectMany(ReadFact)]);
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException)
        {
            return null;
        }
    }

    private static IEnumerable<NoticeAnswer> ReadAnswers(JsonElement item) =>
        GetText(item, "id") is { } id
            ? GetObjects(item, "topics").Select(topic => new NoticeAnswer(
                id,
                GetText(topic, "match") ?? string.Empty,
                GetText(topic, "slug"),
                GetText(topic, "name"),
                GetText(topic, "difference")))
            : [];

    private static Dictionary<string, string> ReadSubjects(JsonElement json) =>
        GetObjects(json, "subjects")
            .Select(subject => (Id: GetText(subject, "id"), Slug: GetText(subject, "slug")))
            .Where(subject => subject is { Id: not null, Slug: not null })
            .DistinctBy(subject => subject.Id)
            .ToDictionary(subject => subject.Id!, subject => subject.Slug!);

    private static IEnumerable<NoticeFact> ReadFact(JsonElement fact)
    {
        if (Enum.TryParse<NoticeRuleField>(GetText(fact, "field"), ignoreCase: true, out var field)
            && Enum.IsDefined(field)
            && GetText(fact, "value") is { } value
            && GetText(fact, "excerpt") is { } excerpt)
        {
            yield return new NoticeFact(field, value, excerpt, GetText(fact, "subject"));
        }
    }

    private static IEnumerable<JsonElement> GetObjects(JsonElement json, string name) =>
        json.TryGetProperty(name, out var list) && list.ValueKind == JsonValueKind.Array
            ? list.EnumerateArray().Where(item => item.ValueKind == JsonValueKind.Object)
            : [];

    private static string? GetText(JsonElement json, string name) =>
        !json.TryGetProperty(name, out var value)
            ? null
            : value.ValueKind switch
            {
                JsonValueKind.String => value.GetString(),
                JsonValueKind.Number => value.GetRawText(),
                _ => null,
            };
}
