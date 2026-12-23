using Microsoft.EntityFrameworkCore;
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

    public Task<StudyRoutine> GetRoutineAsync(Guid userId, CancellationToken cancellationToken) =>
        db.GetRoutineAsync(userId, clock.GetSaoPauloToday(), cancellationToken);

    public async Task SetRoutineAsync(Guid userId, StudyRoutine routine, CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginUserTransactionAsync(userId, cancellationToken);

        var today = clock.GetSaoPauloToday();
        var startsOn = today.GetMonday();
        await db.StudyAvailabilities.Where(time => time.UserId == userId).ExecuteDeleteAsync(cancellationToken);
        await db.StudyRestrictions
            .Where(restriction => restriction.UserId == userId
                && (restriction.Date == null || restriction.Date >= today || restriction.Date < startsOn))
            .ExecuteDeleteAsync(cancellationToken);
        db.AddRange(routine.Availability.Select(time => new StudyAvailability
        {
            UserId = userId,
            DayOfWeek = time.DayOfWeek,
            StartsAt = time.Start,
            EndsAt = time.End,
        }));
        var current = routine.Restrictions.Where(restriction => !(restriction.Date < today));
        db.AddRange(current.Select(restriction => new StudyRestriction
        {
            UserId = userId,
            DayOfWeek = restriction.DayOfWeek,
            Date = restriction.Date,
            StartsAt = restriction.Start,
            EndsAt = restriction.End,
        }));
        await db.SaveChangesAsync(cancellationToken);

        await db.ForgetPlanAsync(userId, startsOn, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<(StudyWeekResponse? Week, StudyPlanError? Error)> EnsureWeekAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginUserTransactionAsync(userId, cancellationToken);

        var (context, error) = await db.LoadPlanContextAsync(userId, clock.GetSaoPauloNow(), cancellationToken);
        if (context is null)
        {
            return (null, error);
        }

        var today = context.Today;
        var week = await db.GetOrAddWeekAsync(userId, context, cancellationToken);
        if (WeekPlan.IsOutdated(week, context))
        {
            await db.PlanAgainAsync(week, context, clock.GetUtcNow(), cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);

        var examNotices = GetExamNotices(week, context);
        return (
            new StudyWeekResponse(
                week.StartsOn,
                week.StartsOn.AddDays(DaysPerWeek - 1),
                today,
                context.Notices[0].ExamDate,
                GetMissedDay(week, context),
                GetDaysOff(week.StartsOn, context.Routine),
                await db.GetWeekSessionsAsync(week, context.Totals, today, cancellationToken),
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
        return await db.GetWeekSessionsAsync(week, totals, today, cancellationToken);
    }

    public async Task<IReadOnlyList<DateOnly>> GetDaysOffAsync(Guid userId, CancellationToken cancellationToken)
    {
        var startsOn = clock.GetSaoPauloToday().GetMonday();
        return GetDaysOff(startsOn, await db.GetRoutineAsync(userId, startsOn, cancellationToken));
    }

    private static List<StudyWeekExamNoticeResponse> GetExamNotices(StudyWeek week, PlanContext context)
    {
        var studyDates = ExamForecast.GetStudyDates(
            context.FreeRoutine,
            context.GetTopics(week.Sessions),
            GetKnownStudyDates(week, context.CompletedCounts, context.Today),
            week.StartsOn.AddDays(DaysPerWeek));

        return
        [
            .. context.Notices.Select(notice => new StudyWeekExamNoticeResponse(
                notice.Slug,
                notice.Name,
                notice.ExamDate,
                notice.ExamDate is { } examDate
                    ? GetForecast(notice.Topics, studyDates, context.FreeRoutine, examDate, context.Now)
                    : null)),
        ];
    }

    private static List<DateOnly> GetDaysOff(DateOnly startsOn, StudyRoutine routine) =>
        [.. routine.DaysOff.Where(date => date.GetMonday() == startsOn).Order()];

    private static DateOnly? GetMissedDay(StudyWeek week, PlanContext context)
    {
        var today = context.Today;
        var wasPlannedToday = week.PlannedAt is { } plannedAt && DateOnly.FromDateTime(plannedAt.ToSaoPaulo()) == today;

        return wasPlannedToday && week.Sessions.Any(session => session.IsPending(today))
            ? week.Sessions.Where(context.IsMissed).Max(session => (DateOnly?)session.Date)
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
}
