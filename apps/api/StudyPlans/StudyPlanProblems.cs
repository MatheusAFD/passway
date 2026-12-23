using Microsoft.AspNetCore.Http.HttpResults;

namespace Passway.Api.StudyPlans;

internal static class StudyPlanProblems
{
    public static ProblemHttpResult Describe(StudyPlanError error) => TypedResults.Problem(
        GetDetail(error),
        statusCode: StatusCodes.Status409Conflict,
        extensions: new Dictionary<string, object?> { ["reason"] = error });

    public static RouteHandlerBuilder ProducesStudyPlanProblem(this RouteHandlerBuilder route) =>
        route.Produces<StudyPlanProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json");

    private static string GetDetail(StudyPlanError error) => error switch
    {
        StudyPlanError.NoExamNotice => "Escolha um edital para começar.",
        StudyPlanError.NoRoutine => "Marque ao menos um horário livre antes de montar a semana.",
        StudyPlanError.ExamPassed => "A data da prova já passou. Mude a data ou escolha outro edital.",
        _ => throw new ArgumentOutOfRangeException(nameof(error), error, message: null),
    };
}
