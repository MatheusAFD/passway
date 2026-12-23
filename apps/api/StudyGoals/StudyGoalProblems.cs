using Microsoft.AspNetCore.Http.HttpResults;
using Passway.Domain.StudyPlans;

namespace Passway.Api.StudyGoals;

internal static class StudyGoalProblems
{
    public static ProblemHttpResult Describe(StudyGoalError error) => error switch
    {
        StudyGoalError.ExamDatePassed => Problem("A data da prova já passou."),
        StudyGoalError.ExamDateTooFar => Problem(
            $"Escolha uma data nos próximos {StudyGoalService.MaxYearsUntilExam} anos."),
        StudyGoalError.LimitReached => Problem(
            $"Você já estuda para {StudyGoalRules.MaxGoals} editais. Remova um para adicionar outro.",
            StatusCodes.Status409Conflict),
        _ => throw new ArgumentOutOfRangeException(nameof(error), error, message: null),
    };

    private static ProblemHttpResult Problem(string detail, int statusCode = StatusCodes.Status400BadRequest) =>
        TypedResults.Problem(detail, statusCode: statusCode);
}
