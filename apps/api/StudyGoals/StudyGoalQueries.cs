using Microsoft.EntityFrameworkCore;
using Passway.Data;

namespace Passway.Api.StudyGoals;

internal static class StudyGoalQueries
{
    public static async Task<IReadOnlyList<StudiedNotice>> GetStudiedNoticesAsync(
        this AppDbContext db,
        Guid userId,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var goals = await db.StudyGoals
            .AsNoTracking()
            .Where(goal => goal.UserId == userId)
            .OrderBy(goal => goal.ExamNotice.Name)
            .ThenBy(goal => goal.ExamNotice.Slug)
            .Select(goal => new
            {
                goal.ExamNoticeId,
                goal.ExamNotice.Slug,
                goal.ExamNotice.Name,
                OwnExamDate = goal.ExamDate,
                ExamDate = goal.ExamDate ?? goal.ExamNotice.ExamDate,
                goal.Priority,
            })
            .ToListAsync(cancellationToken);

        return
        [
            .. goals
                .Select(goal => new StudiedNotice(
                    goal.ExamNoticeId,
                    goal.Slug,
                    goal.Name,
                    goal.ExamDate,
                    goal.OwnExamDate is not null,
                    goal.ExamDate < today,
                    goal.Priority))
                .OrderBy(notice => notice.UpcomingExamDate is null)
                .ThenBy(notice => notice.UpcomingExamDate)
                .ThenBy(notice => notice.HasExamPassed),
        ];
    }

    public static IReadOnlyList<StudiedNotice> WithSlug(this IReadOnlyList<StudiedNotice> notices, string? slug) =>
        slug is null ? notices : [.. notices.Where(notice => notice.Slug == slug)];

    public static IReadOnlyList<Guid> GetIds(this IReadOnlyList<StudiedNotice> notices) =>
        [.. notices.Select(notice => notice.Id)];
}
