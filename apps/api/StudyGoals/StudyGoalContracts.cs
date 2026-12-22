using Passway.Api.Validation;

namespace Passway.Api.StudyGoals;

public sealed record SetStudyGoalRequest([NoControlCharacters] string ExamNoticeSlug, DateOnly? ExamDate = null);

internal sealed record StudyGoalResponse(string ExamNoticeSlug, string ExamNoticeName, DateOnly? ExamDate);
