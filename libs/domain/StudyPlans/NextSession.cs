namespace Passway.Domain.StudyPlans;

public sealed record NextSession(Guid SessionId, StudyNowCase Case, StudyNowReason Reason);
