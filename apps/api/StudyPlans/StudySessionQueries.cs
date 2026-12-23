using Microsoft.EntityFrameworkCore;
using Passway.Data;
using Passway.Data.Entities;
using Passway.Domain.StudyPlans;

namespace Passway.Api.StudyPlans;

internal static class StudySessionQueries
{
    public static IQueryable<StudySession> GetSessionsOf(this AppDbContext db, Guid userId) =>
        db.StudySessions.Where(session =>
            db.StudyWeeks.Any(week => week.Id == session.StudyWeekId && week.UserId == userId));

    public static async Task<StudyWeek> GetOrAddWeekAsync(
        this AppDbContext db,
        Guid userId,
        DateOnly startsOn,
        Guid primaryNoticeId,
        DateOnly? primaryExamDate,
        CancellationToken cancellationToken)
    {
        var week = await db.StudyWeeks
            .AsSplitQuery()
            .Include(week => week.ExamNotices)
            .Include(week => week.Sessions)
            .SingleOrDefaultAsync(week => week.UserId == userId && week.StartsOn == startsOn, cancellationToken);
        if (week is null)
        {
            week = new StudyWeek
            {
                UserId = userId,
                StartsOn = startsOn,
                ExamNoticeId = primaryNoticeId,
                ExamDate = primaryExamDate,
            };
            db.StudyWeeks.Add(week);
        }

        return week;
    }

    public static Task<List<ServedNotice>> GetServedNoticesAsync(
        this AppDbContext db,
        Guid userId,
        CancellationToken cancellationToken) =>
        db.StudyGoals
            .AsNoTracking()
            .Where(goal => goal.UserId == userId)
            .OrderBy(goal => goal.ExamDate ?? goal.ExamNotice.ExamDate)
            .ThenBy(goal => goal.ExamNotice.Name)
            .ThenBy(goal => goal.ExamNotice.Slug)
            .Select(goal => new ServedNotice(
                goal.ExamNotice.Slug,
                goal.ExamNotice.Name,
                goal.ExamDate ?? goal.ExamNotice.ExamDate,
                goal.ExamNotice.Subjects
                    .SelectMany(subject => subject.Items)
                    .SelectMany(item => item.Topics)
                    .Select(topic => topic.Id)
                    .ToList()))
            .ToListAsync(cancellationToken);

    public static int GetMinutes(this StudySession session) => (int)(session.EndsAt - session.StartsAt).TotalMinutes;

    public static SessionTopic? GetSessionTopic(this StudySession session) =>
        session.Topic is { } topic ? new SessionTopic(topic.Id, topic.SubjectId) : null;

    public static bool IsMissed(this StudySession session, DateOnly today) =>
        session is { Kind: StudySessionKind.Study, IsExtra: false, CompletedAt: null } && session.Date < today;

    public static bool IsPending(this StudySession session, DateOnly today) =>
        session is { IsExtra: false, CompletedAt: null } && session.Date >= today;

    public static bool CanBeReplaced(this StudySession session, DateTime now) =>
        session is { IsExtra: false, StartedAt: null, CompletedAt: null }
        && session.Date.ToDateTime(session.StartsAt) > now;

    public static bool IsAbandonedExtra(this StudySession session, DateOnly today) =>
        session is { IsExtra: true, CompletedAt: null } && session.Date < today;
}
