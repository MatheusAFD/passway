namespace Passway.Domain.StudyPlans;

public static class StudyRoutineValidator
{
    public const int ShortestSession = 25;

    private const int MaxEntries = 50;

    private const string EndBeforeStart = "O fim precisa ser depois do início.";

    public static IReadOnlyList<string> Validate(StudyRoutine routine)
    {
        if (routine.Availability.Count > MaxEntries || routine.Restrictions.Count > MaxEntries)
        {
            return [$"A rotina aceita até {MaxEntries} horários e {MaxEntries} restrições."];
        }

        IEnumerable<string?> errors =
        [
            .. routine.Availability.Select(FindError),
            .. routine.Restrictions.Select(FindError),
            HasOverlap(routine.Availability) ? "Dois horários livres do mesmo dia não podem se cruzar." : null,
        ];
        return [.. errors.OfType<string>().Distinct()];
    }

    private static string? FindError(AvailableTime time)
    {
        if (time.End <= time.Start)
        {
            return EndBeforeStart;
        }

        return (time.End - time.Start).TotalMinutes < ShortestSession
            ? $"Cada horário livre precisa ter ao menos {ShortestSession} minutos."
            : null;
    }

    private static string? FindError(TimeRestriction restriction)
    {
        if (restriction.DayOfWeek is null == restriction.Date is null)
        {
            return "Cada restrição precisa de um dia da semana ou de uma data.";
        }

        if (restriction.Start is null != restriction.End is null)
        {
            return "Informe o início e o fim da restrição, ou deixe o dia todo.";
        }

        return restriction.End <= restriction.Start ? EndBeforeStart : null;
    }

    private static bool HasOverlap(IReadOnlyList<AvailableTime> availability) => availability
        .GroupBy(time => time.DayOfWeek)
        .Select(day => day.OrderBy(time => time.Start).ToList())
        .Any(day => day.Zip(day.Skip(1)).Any(pair => pair.Second.Start < pair.First.End));
}
