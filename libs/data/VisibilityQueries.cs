using Passway.Data.Entities;

namespace Passway.Data;

public static class VisibilityQueries
{
    public static IQueryable<T> VisibleTo<T>(this IQueryable<T> content, Guid userId)
        where T : class, IOwned =>
        content.Where(item => item.OwnerId == null || item.OwnerId == userId);

    public static IQueryable<ExamNotice> VisibleTo(this IQueryable<ExamNotice> notices, Guid userId) =>
        notices.VisibleTo<ExamNotice>(userId).Where(notice => notice.RemovedAt == null);

    public static IQueryable<T> Shared<T>(this IQueryable<T> content)
        where T : class, IOwned =>
        content.Where(item => item.OwnerId == null);
}
