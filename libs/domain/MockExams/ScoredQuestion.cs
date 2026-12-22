namespace Passway.Domain.MockExams;

public sealed record ScoredQuestion(decimal Points, string? Choice, string? CorrectChoice, bool IsVoided)
{
    public QuestionOutcome Outcome => this switch
    {
        { IsVoided: true } => QuestionOutcome.Voided,
        { Choice: null } => QuestionOutcome.Blank,
        _ when Choice == CorrectChoice => QuestionOutcome.Correct,
        _ => QuestionOutcome.Wrong,
    };
}
