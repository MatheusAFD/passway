namespace Passway.Domain.StudyPlans;

public static class StudyCalendar
{
    private const int LongestSession = 50;

    private const int Break = 10;

    private const int StartStep = 5;

    /// <summary>Lists what is left of the availability from a moment until a date, which is excluded.</summary>
    public static IReadOnlyList<StudySlot> GetFreeTime(StudyRoutine routine, DateTime from, DateOnly until) =>
        GetFreeTime(routine, from, until, []);

    public static IReadOnlyList<StudySlot> GetSessionSlots(
        StudyRoutine routine,
        DateTime from,
        DateOnly until,
        IReadOnlyList<StudySlot> busy) =>
        [.. GetFreeTime(routine, from, until, busy).SelectMany(Split)];

    private static List<StudySlot> GetFreeTime(
        StudyRoutine routine,
        DateTime from,
        DateOnly until,
        IReadOnlyList<StudySlot> busy)
    {
        var firstDate = DateOnly.FromDateTime(from);
        List<StudySlot> free = [];
        for (var date = firstDate; date < until; date = date.AddDays(1))
        {
            IEnumerable<TimeRange> ranges = GetAvailability(routine, date);
            foreach (var restriction in routine.Restrictions.Where(restriction => AppliesTo(restriction, date)))
            {
                ranges = Remove(
                    ranges,
                    new(restriction.Start ?? TimeOnly.MinValue, restriction.End ?? TimeOnly.MaxValue));
            }

            foreach (var slot in busy.Where(slot => slot.Date == date))
            {
                ranges = Remove(ranges, new(slot.Start, AddWithinDay(slot.End, Break)));
            }

            if (date == firstDate)
            {
                ranges = Remove(ranges, new(TimeOnly.MinValue, RoundUp(TimeOnly.FromDateTime(from))));
            }

            free.AddRange(ranges.Select(range => new StudySlot(date, range.Start, range.End)));
        }

        return free;
    }

    private static List<TimeRange> GetAvailability(StudyRoutine routine, DateOnly date)
    {
        List<TimeRange> ranges = [];
        foreach (var time in routine.Availability
            .Where(time => time.DayOfWeek == date.DayOfWeek)
            .OrderBy(time => time.Start))
        {
            if (ranges.Count > 0 && ranges[^1].End == time.Start)
            {
                ranges[^1] = ranges[^1] with { End = time.End };
            }
            else
            {
                ranges.Add(new(time.Start, time.End));
            }
        }

        return ranges;
    }

    private static bool AppliesTo(TimeRestriction restriction, DateOnly date) =>
        restriction.Date == date || restriction.DayOfWeek == date.DayOfWeek;

    private static List<TimeRange> Remove(IEnumerable<TimeRange> ranges, TimeRange removed)
    {
        List<TimeRange> left = [];
        foreach (var range in ranges)
        {
            if (removed.End <= range.Start || removed.Start >= range.End)
            {
                left.Add(range);
                continue;
            }

            if (removed.Start > range.Start)
            {
                left.Add(range with { End = removed.Start });
            }

            if (removed.End < range.End)
            {
                left.Add(range with { Start = removed.End });
            }
        }

        return left;
    }

    private static IEnumerable<StudySlot> Split(StudySlot slot)
    {
        var start = slot.Start;
        var left = GetMinutes(slot);
        while (left >= StudyRoutineValidator.ShortestSession)
        {
            var length = Math.Min(left, LongestSession);
            yield return slot with { Start = start, End = start.AddMinutes(length) };
            start = start.AddMinutes(length + Break);
            left -= length + Break;
        }
    }

    private static int GetMinutes(StudySlot slot) => (int)(slot.End - slot.Start).TotalMinutes;

    private static TimeOnly RoundUp(TimeOnly time)
    {
        var step = TimeSpan.FromMinutes(StartStep).Ticks;
        var ticks = (time.Ticks + step - 1) / step * step;
        return ticks > TimeOnly.MaxValue.Ticks ? TimeOnly.MaxValue : new TimeOnly(ticks);
    }

    private static TimeOnly AddWithinDay(TimeOnly time, int minutes)
    {
        var result = time.AddMinutes(minutes, out var wrappedDays);
        return wrappedDays > 0 ? TimeOnly.MaxValue : result;
    }

    private readonly record struct TimeRange(TimeOnly Start, TimeOnly End);
}
