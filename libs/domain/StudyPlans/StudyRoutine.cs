namespace Passway.Domain.StudyPlans;

public sealed record StudyRoutine(
    IReadOnlyList<AvailableTime> Availability,
    IReadOnlyList<TimeRestriction> Restrictions)
{
    public StudyRoutine WithoutDays(IEnumerable<DateOnly> dates) => this with
    {
        Restrictions =
        [
            .. Restrictions,
            .. dates.Select(date => new TimeRestriction(DayOfWeek: null, date, Start: null, End: null)),
        ],
    };
}
