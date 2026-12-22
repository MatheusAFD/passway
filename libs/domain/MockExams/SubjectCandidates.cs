namespace Passway.Domain.MockExams;

/// <param name="QuestionCount">How many questions the subject has in the real exam.</param>
public sealed record SubjectCandidates(int QuestionCount, IReadOnlyList<QuestionCandidate> Questions);
