namespace Passway.Domain.StudyPlans;

public sealed record StudyRoutine(
    IReadOnlyList<AvailableTime> Availability,
    IReadOnlyList<TimeRestriction> Restrictions)
{
    public IEnumerable<DateOnly> DaysOff => Restrictions
        .Where(restriction => restriction is { Start: null, End: null })
        .Select(restriction => restriction.Date)
        .OfType<DateOnly>()
        .Distinct();

    public bool IsDayOff(DateOnly date) => DaysOff.Contains(date);

    public StudyRoutine WithoutDays(IEnumerable<DateOnly> dates) => this with
    {
        Restrictions =
        [
            .. Restrictions,
            .. dates.Select(date => new TimeRestriction(DayOfWeek: null, date, Start: null, End: null)),
        ],
    };
}
