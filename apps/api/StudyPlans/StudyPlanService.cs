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
        var totals = await GetTopicTotalsAsync(db, studied.GetIds(), userId, cancellationToken);
        var completedCounts = await CountCompletedSessionsAsync(userId, cancellationToken);
        var week = await GetOrAddWeekAsync(userId, GetMonday(today), primary, cancellationToken);
        var freeRoutine = routine.WithoutDays(notices.Select(notice => notice.ExamDate).OfType<DateOnly>());

        if (MustPlan(week, notices, today))
        {
            RemoveUpcoming(week, now);
            SetNotices(week, notices, today);
            week.PlannedAt = clock.GetUtcNow();
            AddSessions(week, freeRoutine, ToPlanTopics(notices, totals, completedCounts, week, today), now);
            await db.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);

        var studyDates = ExamForecast.GetStudyDates(
            freeRoutine,
            ToPlanTopics(notices, totals, completedCounts, week, today),
            GetKnownStudyDates(week, completedCounts, today),
            week.StartsOn.AddDays(DaysPerWeek));
        List<StudyWeekExamNoticeResponse> examNotices =
        [
            .. notices.Select(notice => new StudyWeekExamNoticeResponse(
                notice.Slug,
                notice.Name,
                notice.ExamDate,
                notice.ExamDate is { } examDate
                    ? GetForecast(notice.Topics, studyDates, freeRoutine, examDate, now)
                    : null)),
        ];

        return (
            new StudyWeekResponse(
                week.StartsOn,
                week.StartsOn.AddDays(DaysPerWeek - 1),
                today,
                primary.ExamDate,
                GetMissedDay(week, today),
                await GetSessionsAsync(week, totals, cancellationToken),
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
        var today = clock.GetSaoPauloToday();
        var startsOn = GetMonday(today);
        var studiedIds = await db.StudyGoals
            .Where(goal => goal.UserId == userId)
            .Select(goal => goal.ExamNoticeId)
            .ToListAsync(cancellationToken);
        var week = await db.StudyWeeks
            .AsNoTracking()
            .Where(week => week.UserId == userId
                && week.StartsOn == startsOn
                && week.ExamNotices.All(planned =>
                    planned.ExamDate < today || studiedIds.Contains(planned.ExamNoticeId)))
            .SingleOrDefaultAsync(cancellationToken);
        if (week is null)
        {
            return [];
        }

        var totals = await GetTopicTotalsAsync(db, studiedIds, userId, cancellationToken);
        return await GetSessionsAsync(week, totals, cancellationToken);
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

    private static void SetNotices(StudyWeek week, List<PlannedNotice> notices, DateOnly today)
    {
        week.ExamNoticeId = notices[0].Id;
        week.ExamDate = notices[0].ExamDate;
        var replaced = week.ExamNotices
            .Where(planned => !HasExamPassed(planned, today)
                || notices.Exists(notice => notice.Id == planned.ExamNoticeId))
            .ToList();
        foreach (var planned in replaced)
        {
            week.ExamNotices.Remove(planned);
        }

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

    private static bool HasExamPassed(StudyWeekExamNotice planned, DateOnly today) => planned.ExamDate < today;

    private static bool WasPlannedWith(StudyWeek week, List<PlannedNotice> notices, DateOnly today) =>
        week.ExamNotices
            .Where(planned => !HasExamPassed(planned, today))
            .Select(planned => (planned.ExamNoticeId, planned.ExamDate, planned.Priority))
            .ToHashSet()
            .SetEquals(notices.Select(notice => (notice.Id, notice.ExamDate, notice.Priority)));

    private static bool MustPlan(StudyWeek week, List<PlannedNotice> notices, DateOnly today) =>
        week.PlannedAt is not { } plannedAt
        || !WasPlannedWith(week, notices, today)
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
            week.StartsOn.AddDays(DaysPerWeek),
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
        List<PlannedNotice> notices,
        Dictionary<Guid, TopicTotal> totals,
        Dictionary<Guid, int> completedCounts,
        StudyWeek week,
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
                    + week.Sessions.Count(session => session.TopicId == demands.Key.Id && IsPending(session, today)))),
    ];

    private static DateOnly? GetMissedDay(StudyWeek week, DateOnly today)
    {
        var wasPlannedToday = week.PlannedAt is { } plannedAt && DateOnly.FromDateTime(plannedAt.ToSaoPaulo()) == today;

        return wasPlannedToday && week.Sessions.Any(session => IsPending(session, today))
            ? week.Sessions.Where(session => IsMissed(session, today)).Max(session => (DateOnly?)session.Date)
            : null;
    }

    private static Dictionary<Guid, DateOnly> GetKnownStudyDates(
        StudyWeek week,
        Dictionary<Guid, int> completedCounts,
        DateOnly today)
    {
        var studyDates = completedCounts.Keys.ToDictionary(topicId => topicId, _ => DateOnly.MinValue);
        var pending = week.Sessions.Where(session => IsPending(session, today)).OrderBy(session => session.Date);
        foreach (var session in pending)
        {
            if (session.TopicId is { } topicId)
            {
                studyDates.TryAdd(topicId, session.Date);
            }
        }

        return studyDates;
    }

    private static StudyForecastResponse GetForecast(
        List<NoticeTopic> topics,
        IReadOnlyDictionary<Guid, DateOnly> studyDates,
        StudyRoutine routine,
        DateOnly examDate,
        DateTime now)
    {
        var freeMinutes = StudyCalendar.GetFreeTime(routine, now, examDate)
            .Sum(slot => (slot.End - slot.Start).TotalMinutes);
        var covered = topics
            .Where(topic => studyDates.TryGetValue(topic.Id, out var studyDate) && studyDate < examDate)
            .ToList();

        return new StudyForecastResponse(
            (int)freeMinutes,
            covered.Count,
            topics.Count,
            Math.Round(covered.Sum(topic => topic.Share), ShareDecimals));
    }

    private async Task<List<StudySessionResponse>> GetSessionsAsync(
        StudyWeek week,
        Dictionary<Guid, TopicTotal> totals,
        CancellationToken cancellationToken)
    {
        var sessions = await db.StudySessions
            .AsNoTracking()
            .Where(session => session.StudyWeekId == week.Id)
            .Include(session => session.Topic!.Subject)
            .OrderBy(session => session.Date)
            .ThenBy(session => session.StartsAt)
            .ToListAsync(cancellationToken);
        var notices = await GetServedNoticesAsync(week, cancellationToken);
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
                [.. notices.Where(notice => notice.IsServedBy(session)).Select(notice => notice.Slug)]);
        })];
    }

    private Task<List<ServedNotice>> GetServedNoticesAsync(StudyWeek week, CancellationToken cancellationToken) =>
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

    private sealed record ServedNotice(string Slug, DateOnly? ExamDate, List<Guid> TopicIds)
    {
        public bool IsServedBy(StudySession session) =>
            !(ExamDate < session.Date)
            && (session.TopicId is not { } topicId || TopicIds.Contains(topicId));
    }
}
