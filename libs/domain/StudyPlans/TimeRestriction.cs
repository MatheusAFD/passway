namespace Passway.Domain.StudyPlans;

public sealed record TimeRestriction(DayOfWeek? DayOfWeek, DateOnly? Date, TimeOnly? Start, TimeOnly? End);
