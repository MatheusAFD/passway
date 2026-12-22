namespace Passway.Domain.MockExams;

public sealed record MockExamScore(
    decimal Points,
    decimal MaxPoints,
    int Correct,
    int Wrong,
    int Blank,
    int Voided)
{
    /// <summary>Everyone earns the points of a voided question, as in the real exam.</summary>
    public static MockExamScore Calculate(IReadOnlyCollection<ScoredQuestion> questions, decimal penalty)
    {
        return new(
            SumPoints(QuestionOutcome.Correct) + SumPoints(QuestionOutcome.Voided)
                - (penalty * SumPoints(QuestionOutcome.Wrong)),
            questions.Sum(question => question.Points),
            Count(QuestionOutcome.Correct),
            Count(QuestionOutcome.Wrong),
            Count(QuestionOutcome.Blank),
            Count(QuestionOutcome.Voided));

        decimal SumPoints(QuestionOutcome outcome) =>
            questions.Where(question => question.Outcome == outcome).Sum(question => question.Points);

        int Count(QuestionOutcome outcome) => questions.Count(question => question.Outcome == outcome);
    }
}
