using Microsoft.EntityFrameworkCore;
using Passway.Api.Practice;
using Passway.Api.StudyGoals;
using Passway.Data;
using Passway.Data.Entities;
using Passway.Domain;
using Passway.Domain.StudyPlans;
using static Passway.Api.Practice.PracticeQueries;

namespace Passway.Api.StudyPlans;

internal sealed class StudyPlanService(AppDbContext db, TimeProvider clock)
{
    private const int DaysPerWeek = 7;

    private const int ShareDecimals = 4;

    public async Task<StudyRoutine> GetRoutineAsync(Guid userId, CancellationToken cancellationToken)
    {
        var today = clock.GetSaoPauloToday();
        var availability = await db.StudyAvailabilities
            .Where(time => time.UserId == userId)
            .Select(time => new AvailableTime(time.DayOfWeek, time.StartsAt, time.EndsAt))
            .ToListAsync(cancellationToken);
        var restrictions = await db.StudyRestrictions
            .Where(restriction => restriction.UserId == userId
                && (restriction.Date == null || restriction.Date >= today))
            .Select(restriction => new TimeRestriction(
                restriction.DayOfWeek,
                restriction.Date,
                restriction.StartsAt,
                restriction.EndsAt))
            .ToListAsync(cancellationToken);

        return new StudyRoutine(
            [.. availability.OrderBy(time => DaysSinceMonday(time.DayOfWeek)).ThenBy(time => time.Start)],
            [.. restrictions
                .OrderBy(restriction => restriction.Date)
                .ThenBy(restriction => restriction.DayOfWeek is { } day ? DaysSinceMonday(day) : 0)
                .ThenBy(restriction => restriction.Start)]);
    }

    public async Task SetRoutineAsync(Guid userId, StudyRoutine routine, CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginUserTransactionAsync(userId, cancellationToken);

        await db.StudyAvailabilities.Where(time => time.UserId == userId).ExecuteDeleteAsync(cancellationToken);
        await db.StudyRestrictions
            .Where(restriction => restriction.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken);
        db.AddRange(routine.Availability.Select(time => new StudyAvailability
        {
            UserId = userId,
            DayOfWeek = time.DayOfWeek,
            StartsAt = time.Start,
            EndsAt = time.End,
        }));
        db.AddRange(routine.Restrictions.Select(restriction => new StudyRestriction
        {
            UserId = userId,
            DayOfWeek = restriction.DayOfWeek,
            Date = restriction.Date,
            StartsAt = restriction.Start,
            EndsAt = restriction.End,
        }));
        await db.SaveChangesAsync(cancellationToken);

        var startsOn = GetMonday(clock.GetSaoPauloToday());
        await db.StudyWeeks
            .Where(week => week.UserId == userId && week.StartsOn == startsOn)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(week => week.PlannedAt, (DateTimeOffset?)null),
                cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<(StudyWeekResponse? Week, StudyPlanError? Error)> EnsureWeekAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginUserTransactionAsync(userId, cancellationToken);

        var now = clock.GetSaoPauloNow();
        var today = DateOnly.FromDateTime(now);
        var studied = await db.GetStudiedNoticesAsync(userId, today, cancellationToken);
        if (studied.Count == 0)
        {
            return (null, StudyPlanError.NoExamNotice);
        }

        if (studied[0].HasExamPassed)
        {
            return (null, StudyPlanError.ExamPassed);
        }

        var routine = await GetRoutineAsync(userId, cancellationToken);
        if (routine.Availability.Count == 0)
        {
            return (null, StudyPlanError.NoRoutine);
        }

        var notices = await GetPlannedNoticesAsync(studied, cancellationToken);
        var primary = notices[0];
        var noticeIds = notices.Select(notice => notice.Id).ToList();
        var totals = await GetTopicTotalsAsync(db, noticeIds, userId, cancellationToken);
        var completedCounts = await CountCompletedSessionsAsync(userId, cancellationToken);
        var week = await GetOrAddWeekAsync(userId, GetMonday(today), primary, cancellationToken);

        if (MustPlan(week, notices, today))
        {
            RemoveUpcoming(week, now);
            SetNotices(week, notices);
            week.PlannedAt = clock.GetUtcNow();
            AddSessions(week, routine, ToPlanTopics(primary, totals, completedCounts, week, today), now);
            await db.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);

        List<StudyWeekExamNoticeResponse> examNotices =
        [
            .. notices.Select(notice =>
            {
                var topics = ToPlanTopics(notice, totals, completedCounts, week, today);
                return new StudyWeekExamNoticeResponse(
                    notice.Slug,
                    notice.Name,
                    notice.ExamDate,
                    notice.ExamDate is { } examDate ? GetForecast(week, routine, topics, examDate, now) : null);
            }),
        ];

        return (
            new StudyWeekResponse(
                week.StartsOn,
                week.StartsOn.AddDays(DaysPerWeek - 1),
                today,
                primary.ExamDate,
                GetMissedDay(week, today),
                await GetSessionsAsync(week.Id, totals, cancellationToken),
                examNotices[0].Forecast,
                examNotices),
            null);
    }

    public async Task<bool> SetCompletedAsync(
        Guid userId,
        Guid sessionId,
        bool isCompleted,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginUserTransactionAsync(userId, cancellationToken);

        var startsOn = GetMonday(clock.GetSaoPauloToday());
        var session = await db.StudyWeeks
            .Where(week => week.UserId == userId && week.StartsOn == startsOn)
            .SelectMany(week => week.Sessions)
            .SingleOrDefaultAsync(session => session.Id == sessionId, cancellationToken);
        if (session is null)
        {
            return false;
        }

        session.CompletedAt = isCompleted ? session.CompletedAt ?? clock.GetUtcNow() : null;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<StudySessionResponse>> GetPlannedSessionsAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var startsOn = GetMonday(clock.GetSaoPauloToday());
        var studiedIds = db.StudyGoals.Where(goal => goal.UserId == userId).Select(goal => goal.ExamNoticeId);
        var week = await db.StudyWeeks
            .AsNoTracking()
            .Include(week => week.ExamNotices)
            .Where(week => week.UserId == userId
                && week.StartsOn == startsOn
                && week.ExamNotices.All(planned => studiedIds.Contains(planned.ExamNoticeId)))
            .SingleOrDefaultAsync(cancellationToken);
        if (week is null)
        {
            return [];
        }

        var noticeIds = week.ExamNotices.Select(planned => planned.ExamNoticeId).ToList();
        var totals = await GetTopicTotalsAsync(db, noticeIds, userId, cancellationToken);
        return await GetSessionsAsync(week.Id, totals, cancellationToken);
    }

    private async Task<List<PlannedNotice>> GetPlannedNoticesAsync(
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
                await GetTopicsAsync(notice.Id, cancellationToken)));
        }

        return notices;
    }

    private async Task<List<NoticeTopic>> GetTopicsAsync(Guid examNoticeId, CancellationToken cancellationToken)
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

    private Task<Dictionary<Guid, int>> CountCompletedSessionsAsync(
        Guid userId,
        CancellationToken cancellationToken) =>
        db.StudyWeeks
            .Where(week => week.UserId == userId)
            .SelectMany(week => week.Sessions)
            .Where(session => session.CompletedAt != null && session.TopicId != null)
            .GroupBy(session => session.TopicId!.Value)
            .Select(group => new { TopicId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(completed => completed.TopicId, completed => completed.Count, cancellationToken);

    private async Task<StudyWeek> GetOrAddWeekAsync(
        Guid userId,
        DateOnly startsOn,
        PlannedNotice primary,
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
                ExamNoticeId = primary.Id,
                ExamDate = primary.ExamDate,
            };
            db.StudyWeeks.Add(week);
        }

        return week;
    }

    private static void SetNotices(StudyWeek week, List<PlannedNotice> notices)
    {
        week.ExamNoticeId = notices[0].Id;
        week.ExamDate = notices[0].ExamDate;
        week.ExamNotices.Clear();
        foreach (var notice in notices)
        {
            week.ExamNotices.Add(new StudyWeekExamNotice
            {
                ExamNoticeId = notice.Id,
                ExamDate = notice.ExamDate,
                Priority = notice.Priority,
            });
        }
    }

    private static bool WasPlannedWith(StudyWeek week, List<PlannedNotice> notices) =>
        week.ExamNotices
            .Select(planned => (planned.ExamNoticeId, planned.ExamDate, planned.Priority))
            .ToHashSet()
            .SetEquals(notices.Select(notice => (notice.Id, notice.ExamDate, notice.Priority)));

    private static bool MustPlan(StudyWeek week, List<PlannedNotice> notices, DateOnly today) =>
        week.PlannedAt is not { } plannedAt
        || !WasPlannedWith(week, notices)
        || week.Sessions.Any(session => IsMissed(session, today)
            && session.Date >= DateOnly.FromDateTime(plannedAt.ToSaoPaulo()));

    private static bool IsMissed(StudySession session, DateOnly today) =>
        session is { Kind: StudySessionKind.Study, CompletedAt: null } && session.Date < today;

    private static bool IsPending(StudySession session, DateOnly today) =>
        session.CompletedAt is null && session.Date >= today;

    private void RemoveUpcoming(StudyWeek week, DateTime now)
    {
        var upcoming = week.Sessions
            .Where(session => session.CompletedAt is null && session.Date.ToDateTime(session.StartsAt) > now)
            .ToList();
        foreach (var session in upcoming)
        {
            week.Sessions.Remove(session);
        }

        db.RemoveRange(upcoming);
    }

    private void AddSessions(StudyWeek week, StudyRoutine routine, List<PlanTopic> topics, DateTime now)
    {
        var today = DateOnly.FromDateTime(now);
        var nextWeek = week.StartsOn.AddDays(DaysPerWeek);
        List<ExistingSession> existing =
        [
            .. week.Sessions.Select(session => new ExistingSession(
                new StudySlot(session.Date, session.StartsAt, session.EndsAt),
                session.TopicId,
                session.CompletedAt is not null)),
        ];
        var slots = StudyCalendar.GetSessionSlots(
            routine,
            now,
            week.ExamDate is { } examDate && examDate < nextWeek ? examDate : nextWeek,
            [.. existing.Select(session => session.Slot)]);

        db.AddRange(WeekPlanner.Plan(slots, topics, existing, today).Select(planned => new StudySession
        {
            StudyWeekId = week.Id,
            Date = planned.Slot.Date,
            StartsAt = planned.Slot.Start,
            EndsAt = planned.Slot.End,
            Kind = planned.TopicId is null ? StudySessionKind.Review : StudySessionKind.Study,
            TopicId = planned.TopicId,
        }));
    }

    private static List<PlanTopic> ToPlanTopics(
        PlannedNotice notice,
        Dictionary<Guid, TopicTotal> totals,
        Dictionary<Guid, int> completedCounts,
        StudyWeek week,
        DateOnly today) =>
    [
        .. notice.Topics.Select(topic => new PlanTopic(
            topic.Id,
            topic.SubjectId,
            topic.Share,
            totals.GetValueOrDefault(topic.Id)?.Answered ?? 0,
            totals.GetValueOrDefault(topic.Id)?.Correct ?? 0,
            completedCounts.GetValueOrDefault(topic.Id)
                + week.Sessions.Count(session => session.TopicId == topic.Id && IsPending(session, today)))),
    ];

    private static DateOnly? GetMissedDay(StudyWeek week, DateOnly today)
    {
        var wasPlannedToday = week.PlannedAt is { } plannedAt && DateOnly.FromDateTime(plannedAt.ToSaoPaulo()) == today;

        return wasPlannedToday && week.Sessions.Any(session => IsPending(session, today))
            ? week.Sessions.Where(session => IsMissed(session, today)).Max(session => (DateOnly?)session.Date)
            : null;
    }

    private static StudyForecastResponse GetForecast(
        StudyWeek week,
        StudyRoutine routine,
        List<PlanTopic> topics,
        DateOnly examDate,
        DateTime now)
    {
        var covered = ExamForecast.GetCoveredTopics(
            routine,
            topics,
            topics.Where(topic => topic.SessionCount > 0).Select(topic => topic.Id).ToHashSet(),
            week.StartsOn.AddDays(DaysPerWeek),
            examDate);

        var freeMinutes = StudyCalendar.GetFreeTime(routine, now, examDate)
            .Sum(slot => (slot.End - slot.Start).TotalMinutes);
        var coveredShare = topics.Where(topic => covered.Contains(topic.Id)).Sum(topic => topic.Share);

        return new StudyForecastResponse(
            (int)freeMinutes,
            covered.Count,
            topics.Count,
            Math.Round(coveredShare, ShareDecimals));
    }

    private async Task<List<StudySessionResponse>> GetSessionsAsync(
        Guid weekId,
        Dictionary<Guid, TopicTotal> totals,
        CancellationToken cancellationToken)
    {
        var sessions = await db.StudySessions
            .AsNoTracking()
            .Where(session => session.StudyWeekId == weekId)
            .Include(session => session.Topic!.Subject)
            .OrderBy(session => session.Date)
            .ThenBy(session => session.StartsAt)
            .ToListAsync(cancellationToken);
        var slugsByTopic = await GetNoticeSlugsByTopicAsync(weekId, cancellationToken);
        var hasMistakes = totals.Values.Any(total => total.Answered > total.Correct);

        return [.. sessions.Select(session =>
        {
            var topicTotal = session.TopicId is { } topicId ? totals.GetValueOrDefault(topicId) : null;
            var minutes = (int)(session.EndsAt - session.StartsAt).TotalMinutes;
            var split = SessionSplit.For(minutes, topicTotal?.Available ?? 0);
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
                session.TopicId is { } id ? [.. slugsByTopic[id]] : []);
        })];
    }

    private async Task<ILookup<Guid, string>> GetNoticeSlugsByTopicAsync(
        Guid weekId,
        CancellationToken cancellationToken)
    {
        var noticeTopics = await db.StudyWeekExamNotices
            .Where(planned => planned.StudyWeekId == weekId)
            .SelectMany(
                planned => planned.ExamNotice!.Subjects
                    .SelectMany(subject => subject.Items)
                    .SelectMany(item => item.Topics),
                (planned, topic) => new
                {
                    TopicId = topic.Id,
                    planned.ExamNotice!.Slug,
                    planned.ExamNotice.Name,
                    planned.ExamDate,
                })
            .Distinct()
            .OrderBy(noticeTopic => noticeTopic.ExamDate)
            .ThenBy(noticeTopic => noticeTopic.Name)
            .ThenBy(noticeTopic => noticeTopic.Slug)
            .ToListAsync(cancellationToken);
        return noticeTopics.ToLookup(noticeTopic => noticeTopic.TopicId, noticeTopic => noticeTopic.Slug);
    }

    private static PracticeMode? GetPracticeMode(TopicTotal? total)
    {
        if (total is null || total.Correct == total.Available)
        {
            return null;
        }

        return total.Answered < total.Available ? PracticeMode.New : PracticeMode.Wrong;
    }

    private static DateOnly GetMonday(DateOnly date) => date.AddDays(-DaysSinceMonday(date.DayOfWeek));

    private static int DaysSinceMonday(DayOfWeek day) => ((int)day + DaysPerWeek - 1) % DaysPerWeek;

    private sealed record PlannedNotice(
        Guid Id,
        string Slug,
        string Name,
        DateOnly? ExamDate,
        StudyPriority Priority,
        List<NoticeTopic> Topics);

    private sealed record NoticeTopic(Guid Id, Guid SubjectId, decimal Share);
}
