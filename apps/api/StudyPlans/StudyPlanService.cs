using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Passway.Api.Practice;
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
        var today = DateOnly.FromDateTime(clock.GetSaoPauloNow());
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

        return new(
            [.. availability.OrderBy(time => DaysSinceMonday(time.DayOfWeek)).ThenBy(time => time.Start)],
            [.. restrictions
                .OrderBy(restriction => restriction.Date)
                .ThenBy(restriction => restriction.DayOfWeek is { } day ? DaysSinceMonday(day) : 0)
                .ThenBy(restriction => restriction.Start)]);
    }

    public async Task SetRoutineAsync(Guid userId, StudyRoutine routine, CancellationToken cancellationToken)
    {
        await using var transaction = await LockPlanAsync(userId, cancellationToken);

        await db.StudyAvailabilities.Where(time => time.UserId == userId).ExecuteDeleteAsync(cancellationToken);
        await db.StudyRestrictions.Where(time => time.UserId == userId).ExecuteDeleteAsync(cancellationToken);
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

        var startsOn = GetMonday(DateOnly.FromDateTime(clock.GetSaoPauloNow()));
        await db.StudyWeeks
            .Where(week => week.UserId == userId && week.StartsOn == startsOn)
            .ExecuteUpdateAsync(
                week => week.SetProperty(w => w.PlannedAt, (DateTimeOffset?)null),
                cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    /// <summary>Returns the current week, planning it only when it is new or no longer stands.</summary>
    public async Task<(StudyWeekResponse? Week, string? Missing)> EnsureWeekAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        await using var transaction = await LockPlanAsync(userId, cancellationToken);

        var now = clock.GetSaoPauloNow();
        var today = DateOnly.FromDateTime(now);
        var goal = await db.StudyGoals
            .Where(goal => goal.UserId == userId)
            .Select(goal => new { goal.ExamNoticeId, ExamDate = goal.ExamDate ?? goal.ExamNotice.ExamDate })
            .SingleOrDefaultAsync(cancellationToken);
        if (goal is null)
        {
            return (null, "Escolha um edital antes de montar a semana.");
        }

        if (goal.ExamDate is not { } examDate || examDate < today)
        {
            return (null, "Escolha a data da prova antes de montar a semana.");
        }

        var routine = await GetRoutineAsync(userId, cancellationToken);
        if (routine.Availability.Count == 0)
        {
            return (null, "Marque ao menos um horário livre antes de montar a semana.");
        }

        var topics = await GetTopicsAsync(goal.ExamNoticeId, cancellationToken);
        var totals = await GetTopicTotalsAsync(db, goal.ExamNoticeId, userId, cancellationToken);
        var completed = await CountCompletedSessionsAsync(userId, cancellationToken);
        var week = await GetOrAddWeekAsync(userId, GetMonday(today), goal.ExamNoticeId, examDate, cancellationToken);

        if (MustPlan(week, goal.ExamNoticeId, examDate, today))
        {
            RemoveUpcoming(week, now);
            week.ExamNoticeId = goal.ExamNoticeId;
            week.ExamDate = examDate;
            week.PlannedAt = clock.GetUtcNow();
            AddSessions(week, routine, ToPlanTopics(topics, totals, completed, week, today), now);
            await db.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);

        return (
            new StudyWeekResponse(
                week.StartsOn,
                week.StartsOn.AddDays(DaysPerWeek - 1),
                today,
                examDate,
                GetMissedDay(week, today),
                await GetSessionsAsync(week.Id, totals, cancellationToken),
                GetForecast(week, routine, ToPlanTopics(topics, totals, completed, week, today), now)),
            null);
    }

    /// <summary>Returns false when the session is not in the person's current week.</summary>
    public async Task<bool> SetCompletedAsync(
        Guid userId,
        Guid sessionId,
        bool isCompleted,
        CancellationToken cancellationToken)
    {
        await using var transaction = await LockPlanAsync(userId, cancellationToken);

        var startsOn = GetMonday(DateOnly.FromDateTime(clock.GetSaoPauloNow()));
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

    // Two tabs of the same person take turns, so a week is never planned twice or over a stale routine.
    private async Task<IDbContextTransaction> LockPlanAsync(Guid userId, CancellationToken cancellationToken)
    {
        var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlAsync(
            $"""SELECT 1 FROM "Users" WHERE "Id" = {userId} FOR NO KEY UPDATE""",
            cancellationToken);
        return transaction;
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
                Items = subject.Items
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
            [.. subjects.Zip(subjectShares, (subject, share) =>
                new SubjectTopics(share, [.. subject.Items.SelectMany(item => item).Select(topic => topic.Id)]))]);

        return
        [
            .. subjects
                .SelectMany(subject => subject.Items)
                .SelectMany(item => item)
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
            .ToDictionaryAsync(row => row.TopicId, row => row.Count, cancellationToken);

    private async Task<StudyWeek> GetOrAddWeekAsync(
        Guid userId,
        DateOnly startsOn,
        Guid examNoticeId,
        DateOnly examDate,
        CancellationToken cancellationToken)
    {
        var week = await db.StudyWeeks
            .Include(week => week.Sessions)
            .SingleOrDefaultAsync(week => week.UserId == userId && week.StartsOn == startsOn, cancellationToken);
        if (week is null)
        {
            week = new StudyWeek
            {
                UserId = userId,
                StartsOn = startsOn,
                ExamNoticeId = examNoticeId,
                ExamDate = examDate,
            };
            db.StudyWeeks.Add(week);
        }

        return week;
    }

    private static bool MustPlan(StudyWeek week, Guid examNoticeId, DateOnly examDate, DateOnly today) =>
        week.PlannedAt is not { } plannedAt
        || week.ExamNoticeId != examNoticeId
        || week.ExamDate != examDate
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
                new(session.Date, session.StartsAt, session.EndsAt),
                session.TopicId,
                session.CompletedAt is not null)),
        ];
        var slots = StudyCalendar.GetSessionSlots(
            routine,
            now,
            nextWeek < week.ExamDate ? nextWeek : week.ExamDate,
            [.. existing.Select(session => session.Slot)]);

        // Added through the context: the ids are already set, so EF Core would take them for existing rows.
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
        List<NoticeTopic> topics,
        Dictionary<Guid, TopicTotal> totals,
        Dictionary<Guid, int> completed,
        StudyWeek week,
        DateOnly today) =>
    [
        .. topics.Select(topic => new PlanTopic(
            topic.Id,
            topic.SubjectId,
            topic.Share,
            totals.GetValueOrDefault(topic.Id)?.Answered ?? 0,
            totals.GetValueOrDefault(topic.Id)?.Correct ?? 0,
            completed.GetValueOrDefault(topic.Id)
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
        DateTime now)
    {
        var covered = ExamForecast.GetCoveredTopics(
            routine,
            topics,
            topics.Where(topic => topic.SessionCount > 0).Select(topic => topic.Id).ToHashSet(),
            week.StartsOn.AddDays(DaysPerWeek),
            week.ExamDate);

        return new(
            (int)StudyCalendar.GetFreeTime(routine, now, week.ExamDate).Sum(slot => (slot.End - slot.Start).TotalMinutes),
            covered.Count,
            topics.Count,
            Math.Round(topics.Where(topic => covered.Contains(topic.Id)).Sum(topic => topic.Share), ShareDecimals));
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
        var hasMistakes = totals.Values.Any(total => total.Answered > total.Correct);

        return [.. sessions.Select(session =>
        {
            var total = session.TopicId is { } topicId ? totals.GetValueOrDefault(topicId) : null;
            var minutes = (int)(session.EndsAt - session.StartsAt).TotalMinutes;
            var split = SessionSplit.For(minutes, total?.Available ?? 0);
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
                session.Kind == StudySessionKind.Review ? reviewMode : GetPracticeMode(total),
                session.CompletedAt is not null);
        })];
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

    private sealed record NoticeTopic(Guid Id, Guid SubjectId, decimal Share);
}
