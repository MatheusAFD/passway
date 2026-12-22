namespace Passway.Domain.MockExams;

public sealed record SubjectCandidates(int ExamQuestionCount, IReadOnlyList<QuestionCandidate> Questions);
