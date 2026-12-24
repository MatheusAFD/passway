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
        var similarTopics = await db.GetSimilarTopicsAsync([.. plannedNotices, .. currentNotices], cancellationToken);
        var savedCounts = await CountSavedQuestionsAsync(db, week, cancellationToken);
        List<TopicSupply> supplies =
        [
            .. totals.Values.Select(total => new TopicSupply(
                new SessionTopic(total.TopicId, total.SubjectId),
                total.Available,
                total.Wrong)),
        ];
        var hasMistakes = totals.Values.Any(total => total.Wrong > 0);

        return [.. sessions.Where(session => !session.IsAbandonedExtra(today)).Select(session =>
        {
            var topicTotal = session.TopicId is { } topicId ? totals.GetValueOrDefault(topicId) : null;
            var minutes = session.GetMinutes();
            var questions = savedCounts.GetValueOrDefault(session.Id)
                ?? SessionQuestionCount.Estimate(minutes, session.GetSessionTopic(), supplies);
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
                SessionSplit.For(minutes, questions.Total).ReadingMinutes,
                questions.Total,
                questions.OutsideTopic,
                session.Kind == StudySessionKind.Review ? reviewMode : GetPracticeMode(topicTotal),
                session.CompletedAt is not null,
                [
                    .. notices
                        .Where(notice => notice.IsServedBy(session.Date, session.TopicId))
                        .Select(notice => notice.Slug),
                ],
                notices.DescribeSimilarTopics(similarTopics, session.Date, session.TopicId),
                session.StartedAt is not null,
                session.IsExtra);
        })];
    }

    private static Task<Dictionary<Guid, SessionQuestionCount>> CountSavedQuestionsAsync(
        AppDbContext db,
        StudyWeek week,
        CancellationToken cancellationToken) =>
        db.StudySessions
            .Where(session => session.StudyWeekId == week.Id && session.StartedAt != null)
            .Select(session => new
            {
                session.Id,
                Usable = session.Questions
                    .Where(chosen => !chosen.Question.IsVoided && chosen.Question.UnusableReason == null)
                    .Select(chosen => new { IsOutside = session.TopicId != null && chosen.Question.TopicId != session.TopicId }),
            })
            .Select(session => new
            {
                session.Id,
                Count = new SessionQuestionCount(
                    session.Usable.Count(),
                    session.Usable.Count(question => question.IsOutside)),
            })
            .ToDictionaryAsync(saved => saved.Id, saved => saved.Count, cancellationToken);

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
