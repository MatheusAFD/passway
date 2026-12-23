using Microsoft.EntityFrameworkCore;
using Passway.Api.StudyGoals;
using Passway.Data;
using Passway.Data.Entities;
using Passway.Domain;
using Passway.Domain.StudyPlans;
using static Passway.Api.Practice.PracticeQueries;

namespace Passway.Api.StudyPlans;

internal static class PlanTopicQueries
{
    public static async Task<PlanTopic?> SuggestTopicAsync(
        this AppDbContext db,
        Guid userId,
        IReadOnlyList<StudiedNotice> studied,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var notices = await db.GetPlannedNoticesAsync(studied, cancellationToken);
        var totals = await GetTopicTotalsAsync(db, studied.GetIds(), userId, cancellationToken);
        var completedCounts = await db.CountCompletedSessionsAsync(userId, cancellationToken);
        var startsOn = today.GetMonday();
        var weekSessions = await db.StudyWeeks
            .AsNoTracking()
            .Where(week => week.UserId == userId && week.StartsOn == startsOn)
            .SelectMany(week => week.Sessions)
            .ToListAsync(cancellationToken);

        return TopicSuggestion.Choose(ToPlanTopics(notices, totals, completedCounts, weekSessions, today), today);
    }

    public static async Task<List<PlannedNotice>> GetPlannedNoticesAsync(
        this AppDbContext db,
        IReadOnlyList<StudiedNotice> studied,
        CancellationToken cancellationToken)
    {
        List<PlannedNotice> notices = [];
        foreach (var notice in studied.Where(notice => !notice.HasExamPassed))
        {
            notices.Add(new PlannedNotice(
                notice.Id,
                notice.Slug,
                notice.Name,
                notice.ExamDate,
                notice.Priority,
                await GetTopicsAsync(db, notice.Id, cancellationToken)));
        }

        return notices;
    }

    public static Task<Dictionary<Guid, int>> CountCompletedSessionsAsync(
        this AppDbContext db,
        Guid userId,
        CancellationToken cancellationToken) =>
        db.StudyWeeks
            .Where(week => week.UserId == userId)
            .SelectMany(week => week.Sessions)
            .Where(session => session.CompletedAt != null && session.TopicId != null)
            .GroupBy(session => session.TopicId!.Value)
            .Select(group => new { TopicId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(completed => completed.TopicId, completed => completed.Count, cancellationToken);

    public static List<PlanTopic> ToPlanTopics(
        List<PlannedNotice> notices,
        Dictionary<Guid, TopicTotal> totals,
        Dictionary<Guid, int> completedCounts,
        IEnumerable<StudySession> weekSessions,
        DateOnly today) =>
    [
        .. notices
            .SelectMany(
                notice => notice.Topics,
                (notice, topic) => new
                {
                    topic.Id,
                    topic.SubjectId,
                    Demand = new ExamDemand(notice.ExamDate, topic.Share, notice.Priority),
                })
            .GroupBy(topic => (topic.Id, topic.SubjectId), topic => topic.Demand)
            .Select(demands => new PlanTopic(
                demands.Key.Id,
                demands.Key.SubjectId,
                [.. demands],
                totals.GetValueOrDefault(demands.Key.Id)?.Answered ?? 0,
                totals.GetValueOrDefault(demands.Key.Id)?.Correct ?? 0,
                completedCounts.GetValueOrDefault(demands.Key.Id)
                    + weekSessions.Count(session => session.TopicId == demands.Key.Id && session.IsPending(today)))),
    ];

    private static async Task<List<NoticeTopic>> GetTopicsAsync(
        AppDbContext db,
        Guid examNoticeId,
        CancellationToken cancellationToken)
    {
        var subjects = await db.ExamNotices
            .Where(notice => notice.Id == examNoticeId)
            .SelectMany(notice => notice.Subjects)
            .OrderBy(subject => subject.Position)
            .Select(subject => new
            {
                subject.Weight,
                subject.QuestionCount,
                TopicsByItem = subject.Items
                    .OrderBy(item => item.Position)
                    .Select(item => item.Topics
                        .OrderBy(topic => topic.Name)
                        .Select(topic => new { topic.Id, topic.SubjectId })
                        .ToList())
                    .ToList(),
            })
            .ToListAsync(cancellationToken);

        var subjectShares = ExamShare.Calculate(
            [.. subjects.Select(subject => new SubjectWeight(subject.Weight, subject.QuestionCount))]);
        var shares = TopicShare.Calculate(
            [.. subjects.Zip(subjectShares, (subject, share) => new SubjectTopics(
                share,
                [.. subject.TopicsByItem.SelectMany(itemTopics => itemTopics).Select(topic => topic.Id)]))]);

        return
        [
            .. subjects
                .SelectMany(subject => subject.TopicsByItem)
                .SelectMany(itemTopics => itemTopics)
                .DistinctBy(topic => topic.Id)
                .Select(topic => new NoticeTopic(topic.Id, topic.SubjectId, shares[topic.Id])),
        ];
    }

    public sealed record PlannedNotice(
        Guid Id,
        string Slug,
        string Name,
        DateOnly? ExamDate,
        StudyPriority Priority,
        List<NoticeTopic> Topics);

    public sealed record NoticeTopic(Guid Id, Guid SubjectId, decimal Share);
}
