namespace Passway.Domain.StudyPlans;

public sealed record SessionQuestion(Guid Id, SessionTopic Topic, QuestionState State);
