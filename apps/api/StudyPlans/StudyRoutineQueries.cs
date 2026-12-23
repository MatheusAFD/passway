using Microsoft.EntityFrameworkCore;
using Passway.Data;
using Passway.Domain.StudyPlans;

namespace Passway.Api.StudyPlans;

internal static class StudyRoutineQueries
{
    public static async Task<StudyRoutine> GetRoutineAsync(
        this AppDbContext db,
        Guid userId,
        DateOnly from,
        CancellationToken cancellationToken)
    {
        var availability = await db.StudyAvailabilities
            .Where(time => time.UserId == userId)
            .Select(time => new AvailableTime(time.DayOfWeek, time.StartsAt, time.EndsAt))
            .ToListAsync(cancellationToken);
        var restrictions = await db.StudyRestrictions
            .Where(restriction => restriction.UserId == userId
                && (restriction.Date == null || restriction.Date >= from))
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
}
