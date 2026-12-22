namespace Passway.Domain.MockExams;

public static class MockExamDraw
{
    /// <summary>
    /// Draws questions for each subject: never answered first, then the ones answered longest ago.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<Guid>> Draw(
        int size,
        IReadOnlyList<SubjectCandidates> subjects,
        Random random)
    {
        var takenIds = new HashSet<Guid>();
        List<List<QuestionCandidate>> pools =
            [.. subjects.Select(subject => subject.Questions.Where(question => takenIds.Add(question.Id)).ToList())];
        var quotas = SubjectQuota.Allocate(
            size,
            [.. subjects.Zip(pools, (subject, pool) => new SubjectSupply(subject.QuestionCount, pool.Count))]);

        return
        [
            .. pools.Zip(quotas, (pool, quota) => (IReadOnlyList<Guid>)
            [
                .. pool
                    .OrderBy(question => question.LastAnsweredAt ?? DateTimeOffset.MinValue)
                    .ThenBy(_ => random.Next())
                    .Take(quota)
                    .Select(question => question.Id),
            ]),
        ];
    }
}
