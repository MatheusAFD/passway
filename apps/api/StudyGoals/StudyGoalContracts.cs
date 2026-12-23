using System.ComponentModel.DataAnnotations;
using Passway.Api.Validation;
using Passway.Domain.StudyPlans;

namespace Passway.Api.StudyGoals;

public sealed record SetStudyGoalRequest([NoControlCharacters] string ExamNoticeSlug, DateOnly? ExamDate = null);

public sealed record SaveStudyGoalRequest(
    DateOnly? ExamDate,
    [EnumDataType(typeof(StudyPriority))] StudyPriority Priority);

internal sealed record StudyGoalResponse(
    string ExamNoticeSlug,
    string ExamNoticeName,
    DateOnly? ExamDate,
    bool HasOwnExamDate,
    bool HasExamPassed,
    StudyPriority Priority);
