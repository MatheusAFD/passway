using System.Text.Json.Serialization;

namespace Passway.Domain.ExamNotices;

[JsonConverter(typeof(JsonStringEnumConverter<TopicMatchKind>))]
public enum TopicMatchKind
{
    Same,
    Similar,
    New,
}

public sealed record NoticeAnswer(string ItemId, string Match, string? Slug, string? Name, string? Difference);

public sealed record TopicMatch(TopicMatchKind Kind, string? Slug, string? Name, string? Difference);
