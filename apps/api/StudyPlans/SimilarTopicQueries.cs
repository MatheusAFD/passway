using Microsoft.EntityFrameworkCore;
using Passway.Data;

namespace Passway.Api.StudyPlans;

internal sealed record SimilarTopicPair(
    Guid TopicId,
    string TopicName,
    Guid KnownTopicId,
    string KnownTopicName,
    string Difference);

internal static class SimilarTopicQueries
{
    public static Task<List<SimilarTopicPair>> GetSimilarTopicsAsync(
        this AppDbContext db,
        IReadOnlyList<ServedNotice> notices,
        CancellationToken cancellationToken)
    {
        var topicIds = notices.SelectMany(notice => notice.TopicIds).Distinct().ToList();
        return db.TopicSimilarities
            .Where(pair => topicIds.Contains(pair.TopicId) && topicIds.Contains(pair.KnownTopicId))
            .OrderBy(pair => pair.Topic.Name)
            .ThenBy(pair => pair.KnownTopic.Name)
            .Select(pair => new SimilarTopicPair(
                pair.TopicId,
                pair.Topic.Name,
                pair.KnownTopicId,
                pair.KnownTopic.Name,
                pair.Difference))
            .ToListAsync(cancellationToken);
    }

    public static IReadOnlyList<SimilarTopicResponse> DescribeSimilarTopics(
        this IReadOnlyList<ServedNotice> notices,
        IReadOnlyList<SimilarTopicPair> pairs,
        DateOnly date,
        Guid? topicId)
    {
        if (topicId is not { } studiedId)
        {
            return [];
        }

        var others = notices.Where(notice => !notice.IsServedBy(date, studiedId)).ToList();
        return
        [
            .. pairs
                .Where(pair => pair.KnownTopicId == studiedId)
                .Select(pair => new SimilarTopicResponse(
                    pair.TopicName, pair.Difference, GetSlugs(pair.TopicId)))
                .Concat(pairs
                    .Where(pair => pair.TopicId == studiedId)
                    .Select(pair => new SimilarTopicResponse(
                        pair.KnownTopicName, Difference: null, GetSlugs(pair.KnownTopicId))))
                .Where(similar => similar.ExamNoticeSlugs.Count > 0),
        ];

        IReadOnlyList<string> GetSlugs(Guid id) =>
            [.. others.Where(notice => notice.IsServedBy(date, id)).Select(notice => notice.Slug)];
    }
}
