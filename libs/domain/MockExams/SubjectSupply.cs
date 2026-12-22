namespace Passway.Domain.MockExams;

/// <param name="QuestionCount">How many questions the subject has in the real exam.</param>
/// <param name="Available">How many questions can be drawn.</param>
public readonly record struct SubjectSupply(int QuestionCount, int Available);
