using Microsoft.EntityFrameworkCore;
using Passway.Api.Practice;
using Passway.Api.StudyGoals;
using Passway.Data;
using Passway.Data.Entities;
using Passway.Domain.StudyPlans;
using static Passway.Api.Practice.PracticeQueries;
using static Passway.Api.StudyPlans.PlanTopicQueries;
using static Passway.Api.StudyPlans.StudyWeekDays;

namespace Passway.Api.StudyPlans;

internal sealed class StudyPlanService(AppDbContext db, TimeProvider clock)
{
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
            [.. availability.OrderBy(time => time.DayOfWeek.CountDaysSinceMonday()).ThenBy(time => time.Start)],
            [.. restrictions
                .OrderBy(restriction => restriction.Date)
                .ThenBy(restriction => restriction.DayOfWeek is { } day ? day.CountDaysSinceMonday() : 0)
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

        var startsOn = clock.GetSaoPauloToday().GetMonday();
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

        var notices = await db.GetPlannedNoticesAsync(studied, cancellationToken);
        var primary = notices[0];
        var totals = await GetTopicTotalsAsync(db, studied.GetIds(), userId, cancellationToken);
        var completedCounts = await db.CountCompletedSessionsAsync(userId, cancellationToken);
        var week = await db.GetOrAddWeekAsync(
            userId,
            today.GetMonday(),
            primary.Id,
            primary.ExamDate,
            cancellationToken);
        var freeRoutine = routine.WithoutDays(notices.Select(notice => notice.ExamDate).OfType<DateOnly>());

        if (MustPlan(week, notices, today))
        {
            RemoveUpcoming(week, now);
            SetNotices(week, notices, today);
            week.PlannedAt = clock.GetUtcNow();
            AddSessions(week, freeRoutine, ToPlanTopics(notices, totals, completedCounts, week.Sessions, today), now);
            await db.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);

        var studyDates = ExamForecast.GetStudyDates(
            freeRoutine,
            ToPlanTopics(notices, totals, completedCounts, week.Sessions, today),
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
                await GetSessionsAsync(week, totals, today, cancellationToken),
                examNotices[0].Forecast,
                examNotices),
            null);
    }

    public async Task<IReadOnlyList<StudySessionResponse>> GetPlannedSessionsAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var today = clock.GetSaoPauloToday();
        var startsOn = today.GetMonday();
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
        return await GetSessionsAsync(week, totals, today, cancellationToken);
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
        || week.Sessions.Any(session => session.IsMissed(today)
            && session.Date >= DateOnly.FromDateTime(plannedAt.ToSaoPaulo()));

    private void RemoveUpcoming(StudyWeek week, DateTime now)
    {
        var upcoming = week.Sessions
            .Where(session => session.CanBeReplaced(now))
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
            .. week.Sessions
                .Where(session => !session.IsExtra || session.CompletedAt is not null)
                .Select(session => new ExistingSession(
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

    private static DateOnly? GetMissedDay(StudyWeek week, DateOnly today)
    {
        var wasPlannedToday = week.PlannedAt is { } plannedAt && DateOnly.FromDateTime(plannedAt.ToSaoPaulo()) == today;

        return wasPlannedToday && week.Sessions.Any(session => session.IsPending(today))
            ? week.Sessions.Where(session => session.IsMissed(today)).Max(session => (DateOnly?)session.Date)
            : null;
    }

    private static Dictionary<Guid, DateOnly> GetKnownStudyDates(
        StudyWeek week,
        Dictionary<Guid, int> completedCounts,
        DateOnly today)
    {
        var studyDates = completedCounts.Keys.ToDictionary(topicId => topicId, _ => DateOnly.MinValue);
        var pending = week.Sessions.Where(session => session.IsPending(today)).OrderBy(session => session.Date);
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
        var plannedNotices = await GetPlannedServedNoticesAsync(week, cancellationToken);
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

    private Task<List<ServedNotice>> GetPlannedServedNoticesAsync(StudyWeek week, CancellationToken cancellationToken) =>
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
