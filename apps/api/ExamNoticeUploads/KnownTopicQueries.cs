using Microsoft.EntityFrameworkCore;
using Passway.Data;

namespace Passway.Api.ExamNoticeUploads;

internal sealed record KnownTopic(
    string Slug,
    string Name,
    string SubjectSlug,
    string SubjectName,
    string? ExamNoticeName,
    string? Text);

internal static class KnownTopicQueries
{
    public static async Task<IReadOnlyList<KnownTopic>> GetKnownTopicsAsync(
        this AppDbContext db,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var topics = await db.Topics
            .VisibleTo(userId)
            .OrderBy(topic => topic.Subject.Name)
            .ThenBy(topic => topic.Name)
            .Select(topic => new
            {
                topic.Id,
                topic.Slug,
                topic.Name,
                SubjectSlug = topic.Subject.Slug,
                SubjectName = topic.Subject.Name,
            })
            .ToListAsync(cancellationToken);
        var items = await db.ExamNotices
            .VisibleTo(userId)
            .OrderByDescending(notice => db.StudyGoals.Any(
                goal => goal.UserId == userId && goal.ExamNoticeId == notice.Id))
            .ThenByDescending(notice => notice.Year)
            .ThenBy(notice => notice.Slug)
            .SelectMany(notice => notice.Subjects, (notice, subject) => new { notice.Name, Subject = subject })
            .SelectMany(
                noticeSubject => noticeSubject.Subject.Items,
                (noticeSubject, item) => new { noticeSubject.Name, item.Text, Item = item })
            .SelectMany(
                noticeItem => noticeItem.Item.Topics,
                (noticeItem, topic) => new { TopicId = topic.Id, noticeItem.Name, noticeItem.Text })
            .ToListAsync(cancellationToken);
        var itemsByTopic = items.ToLookup(item => item.TopicId);

        return
        [
            .. topics.Select(topic =>
            {
                var noticeName = itemsByTopic[topic.Id].FirstOrDefault()?.Name;
                var texts = itemsByTopic[topic.Id].Where(item => item.Name == noticeName).Select(item => item.Text);
                return new KnownTopic(
                    topic.Slug,
                    topic.Name,
                    topic.SubjectSlug,
                    topic.SubjectName,
                    noticeName,
                    noticeName is null ? null : string.Join(' ', texts.Distinct()));
            }),
        ];
    }
}
