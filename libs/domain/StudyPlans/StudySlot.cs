namespace Passway.Domain.StudyPlans;

public sealed record StudySlot(DateOnly Date, TimeOnly Start, TimeOnly End);
