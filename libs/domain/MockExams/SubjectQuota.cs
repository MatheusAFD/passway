namespace Passway.Domain.MockExams;

public static class SubjectQuota
{
    /// <summary>Splits the places as the real exam does. A subject that runs out passes its places on.</summary>
    public static IReadOnlyList<int> Allocate(int size, IReadOnlyList<SubjectSupply> subjects)
    {
        var examQuestionCount = Math.Max(1, subjects.Sum(subject => subject.QuestionCount));
        var quotas = new int[subjects.Count];

        for (var place = 0; place < size; place++)
        {
            var subjectsWithQuestionsLeft = Enumerable.Range(0, subjects.Count)
                .Where(index => quotas[index] < subjects[index].Available)
                .ToList();
            if (subjectsWithQuestionsLeft.Count == 0)
            {
                break;
            }

            quotas[subjectsWithQuestionsLeft.MaxBy(GetPlacesOwed)]++;
        }

        return quotas;

        decimal GetPlacesOwed(int index) =>
            ((decimal)size * subjects[index].QuestionCount / examQuestionCount) - quotas[index];
    }
}
