namespace Passway.Api.StudyGoals;

internal sealed record SetStudyGoalRequest(string ExamNoticeSlug, DateOnly? ExamDate = null);

internal sealed record StudyGoalResponse(string ExamNoticeSlug, string ExamNoticeName, DateOnly? ExamDate);
