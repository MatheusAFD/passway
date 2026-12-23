using Microsoft.EntityFrameworkCore;
using Passway.Data;
using Passway.Data.Entities;
using Passway.Domain.StudyPlans;

namespace Passway.Api.StudyPlans;

internal sealed class DayOffService(AppDbContext db, TimeProvider clock)
{
    public DayOffError? FindPreviewError(DateOnly date)
    {
        var today = clock.GetSaoPauloToday();
        if (date < today)
        {
            return DayOffError.DatePassed;
        }

        return date.GetMonday() == today.GetMonday() ? null : DayOffError.OutsideThisWeek;
    }

    public async Task<(DayOffPreviewResponse? Preview, StudyPlanError? Error)> PreviewAsync(
        Guid userId,
        DateOnly date,
        CancellationToken cancellationToken)
    {
        var (context, error) = await db.LoadPlanContextAsync(userId, clock.GetSaoPauloNow(), cancellationToken);
        if (context is null)
        {
            return (null, error);
        }

        var week = await db.GetWeeksToPlan(userId, context.Today.GetMonday())
                .AsNoTracking()
                .SingleOrDefaultAsync(cancellationToken)
            ?? CreateUnsavedWeek(userId, context);
        var now = WeekPlan.IsOutdated(week, context)
            ? WeekPlan.Create(week, context).Sessions.ToList()
            : week.Sessions.ToList();
        var after = context.Routine.IsDayOff(date)
            ? now
            : WeekPlan.Create(week, context.WithDayOff(date)).Sessions.ToList();
        var topics = await GetTopicsAsync(now.Concat(after), cancellationToken);

        return (DayOffPreview.Create(date, now, after, topics, context.Today), null);
    }

    public async Task<DayOffError?> TakeAsync(Guid userId, DateOnly date, CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginUserTransactionAsync(userId, cancellationToken);

        var today = clock.GetSaoPauloToday();
        if (date < today)
        {
            return DayOffError.DatePassed;
        }

        var routine = await db.GetRoutineAsync(userId, today, cancellationToken);
        if (routine.IsDayOff(date))
        {
            return null;
        }

        if (routine.Restrictions.Count >= StudyRoutineValidator.MaxEntries)
        {
            return DayOffError.RoutineFull;
        }

        db.StudyRestrictions.Add(new StudyRestriction { UserId = userId, Date = date });
        await db.SaveChangesAsync(cancellationToken);
        await PlanAgainAsync(userId, date, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return null;
    }

    public async Task CancelAsync(Guid userId, DateOnly date, CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginUserTransactionAsync(userId, cancellationToken);

        var today = clock.GetSaoPauloToday();
        var cancelled = await db.StudyRestrictions
            .Where(restriction => restriction.UserId == userId
                && restriction.Date == date
                && restriction.Date >= today
                && restriction.StartsAt == null)
            .ExecuteDeleteAsync(cancellationToken);
        if (cancelled > 0)
        {
            await PlanAgainAsync(userId, date, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    private async Task PlanAgainAsync(Guid userId, DateOnly changedDate, CancellationToken cancellationToken)
    {
        var now = clock.GetSaoPauloNow();
        var startsOn = DateOnly.FromDateTime(now).GetMonday();
        if (changedDate.GetMonday() != startsOn)
        {
            return;
        }

        await db.ForgetPlanAsync(userId, startsOn, cancellationToken);
        var (context, _) = await db.LoadPlanContextAsync(userId, now, cancellationToken);
        if (context is null)
        {
            return;
        }

        var week = await db.GetOrAddWeekAsync(userId, context, cancellationToken);
        await db.PlanAgainAsync(week, context, clock.GetUtcNow(), cancellationToken);
    }

    private static StudyWeek CreateUnsavedWeek(Guid userId, PlanContext context) => new()
    {
        UserId = userId,
        StartsOn = context.Today.GetMonday(),
        ExamNoticeId = context.Notices[0].Id,
        ExamDate = context.Notices[0].ExamDate,
    };

    private Task<Dictionary<Guid, Topic>> GetTopicsAsync(
        IEnumerable<StudySession> sessions,
        CancellationToken cancellationToken)
    {
        var ids = sessions.Select(session => session.TopicId).OfType<Guid>().Distinct().ToList();
        return db.Topics
            .AsNoTracking()
            .Include(topic => topic.Subject)
            .Where(topic => ids.Contains(topic.Id))
            .ToDictionaryAsync(topic => topic.Id, cancellationToken);
    }
}
