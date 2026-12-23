using Microsoft.EntityFrameworkCore;
using Passway.Api.Practice;
using Passway.Data;
using Passway.Data.Entities;
using Passway.Domain.StudyPlans;
using static Passway.Api.Practice.PracticeQueries;

namespace Passway.Api.StudyPlans;

internal static class WeekSessionQueries
{
    public static async Task<List<StudySessionResponse>> GetWeekSessionsAsync(
        this AppDbContext db,
        StudyWeek week,
        Dictionary<Guid, TopicTotal> totals,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var sessions = await db.StudySessions
            .AsNoTracking()
            .Where(session => session.StudyWeekId == week.Id)
            .Include(session => session.Topic!.Subject)
            .OrderBy(session => session.Date)
            .ThenBy(session => session.StartsAt)
            .ToListAsync(cancellationToken);
        var plannedNotices = await GetPlannedServedNoticesAsync(db, week, cancellationToken);
        var currentNotices = await db.GetServedNoticesAsync(week.UserId, cancellationToken);
        var hasMistakes = totals.Values.Any(total => total.Answered > total.Correct);

        return [.. sessions.Where(session => !session.IsAbandonedExtra(today)).Select(session =>
        {
            var topicTotal = session.TopicId is { } topicId ? totals.GetValueOrDefault(topicId) : null;
            var split = SessionSplit.For(session.GetMinutes(), topicTotal?.Available ?? 0);
            var notices = session.IsExtra ? currentNotices : plannedNotices;
            PracticeMode? reviewMode = hasMistakes ? PracticeMode.Wrong : null;

            return new StudySessionResponse(
                session.Id,
                session.Date,
                session.StartsAt,
                session.EndsAt,
                session.Kind,
                session.Topic?.Slug,
                session.Topic?.Name,
                session.Topic?.Subject.Name,
                split.ReadingMinutes,
                split.QuestionCount,
                session.Kind == StudySessionKind.Review ? reviewMode : GetPracticeMode(topicTotal),
                session.CompletedAt is not null,
                [
                    .. notices
                        .Where(notice => notice.IsServedBy(session.Date, session.TopicId))
                        .Select(notice => notice.Slug),
                ],
                session.StartedAt is not null,
                session.IsExtra);
        })];
    }

    private static Task<List<ServedNotice>> GetPlannedServedNoticesAsync(
        AppDbContext db,
        StudyWeek week,
        CancellationToken cancellationToken) =>
        db.StudyWeekExamNotices
            .AsNoTracking()
            .Where(planned => planned.StudyWeekId == week.Id
                && db.StudyGoals.Any(goal =>
                    goal.UserId == week.UserId && goal.ExamNoticeId == planned.ExamNoticeId))
            .OrderBy(planned => planned.ExamDate)
            .ThenBy(planned => planned.ExamNotice!.Name)
            .ThenBy(planned => planned.ExamNotice!.Slug)
            .Select(planned => new ServedNotice(
                planned.ExamNotice!.Slug,
                planned.ExamNotice.Name,
                planned.ExamDate,
                planned.ExamNotice.Subjects
                    .SelectMany(subject => subject.Items)
                    .SelectMany(item => item.Topics)
                    .Select(topic => topic.Id)
                    .ToList()))
            .ToListAsync(cancellationToken);

    private static PracticeMode? GetPracticeMode(TopicTotal? total)
    {
        if (total is null || total.Correct == total.Available)
        {
            return null;
        }

        return total.Answered < total.Available ? PracticeMode.New : PracticeMode.Wrong;
    }
}
