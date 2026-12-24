using Passway.Domain.ExamNotices;

namespace Passway.Api.ExamNoticeUploads;

internal static class ConfirmedReview
{
    public static bool IsComplete(
        NoticeReview review,
        IReadOnlyList<ConfirmedSubjectRequest> subjects,
        IReadOnlyCollection<string> knownTopics)
    {
        var known = knownTopics.ToHashSet();
        return HasSame(review.Subjects.Select(subject => subject.Id), subjects.Select(subject => subject.Id))
            && review.Subjects.All(subject => IsComplete(
                subject, subjects.Single(confirmed => confirmed.Id == subject.Id), known));
    }

    private static bool IsComplete(
        NoticeReviewSubjectResponse subject,
        ConfirmedSubjectRequest confirmed,
        HashSet<string> knownTopics) =>
        HasSame(subject.Items.Select(item => item.Id), confirmed.Items.Select(item => item.Id))
        && subject.Items.All(item => IsDecided(
            item, confirmed.Items.Single(answer => answer.Id == item.Id), knownTopics));

    private static bool IsDecided(
        NoticeReviewItemResponse item,
        ConfirmedItemRequest confirmed,
        HashSet<string> knownTopics) =>
        confirmed.IsNotContent
            ? confirmed.Topics.Count == 0
            : confirmed.Topics.Count > 0 && confirmed.Topics.All(topic => IsValid(item, topic, knownTopics));

    private static bool IsValid(
        NoticeReviewItemResponse item,
        ConfirmedTopicRequest topic,
        HashSet<string> knownTopics) => topic.Match switch
        {
            TopicMatchKind.Same => IsKnown(topic, knownTopics),
            TopicMatchKind.Similar => IsKnown(topic, knownTopics)
                && HasName(topic)
                && item.Topics.Any(match => match.Match == TopicMatchKind.Similar && match.Slug == topic.Slug),
            _ => HasName(topic),
        };

    private static bool IsKnown(ConfirmedTopicRequest topic, HashSet<string> knownTopics) =>
        topic.Slug is { } slug && knownTopics.Contains(slug);

    private static bool HasName(ConfirmedTopicRequest topic) => topic.Name?.Trim().Length >= 2;

    private static bool HasSame(IEnumerable<string> expected, IEnumerable<string> actual) =>
        expected.Order(StringComparer.Ordinal).SequenceEqual(actual.Order(StringComparer.Ordinal));
}
