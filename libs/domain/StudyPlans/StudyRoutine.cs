namespace Passway.Domain.StudyPlans;

public sealed record StudyRoutine(
    IReadOnlyList<AvailableTime> Availability,
    IReadOnlyList<TimeRestriction> Restrictions);
