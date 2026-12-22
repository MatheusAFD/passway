namespace Passway.Domain;

public static class ExamShare
{
    public static IReadOnlyList<decimal> Calculate(IReadOnlyList<SubjectWeight> subjects)
    {
        foreach (var subject in subjects)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(subject.Weight, nameof(subjects));
            ArgumentOutOfRangeException.ThrowIfNegative(subject.QuestionCount, nameof(subjects));
        }

        var total = subjects.Sum(Points);

        return total == 0
            ? [.. subjects.Select(_ => 1m / subjects.Count)]
            : [.. subjects.Select(subject => Points(subject) / total)];
    }

    private static decimal Points(SubjectWeight subject) => subject.Weight * subject.QuestionCount;
}
