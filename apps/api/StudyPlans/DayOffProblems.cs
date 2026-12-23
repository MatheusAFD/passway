using Microsoft.AspNetCore.Http.HttpResults;
using Passway.Domain.StudyPlans;

namespace Passway.Api.StudyPlans;

internal static class DayOffProblems
{
    public static ProblemHttpResult Describe(DayOffError error) =>
        TypedResults.Problem(GetDetail(error), statusCode: StatusCodes.Status400BadRequest);

    private static string GetDetail(DayOffError error) => error switch
    {
        DayOffError.DatePassed => "Esse dia já passou.",
        DayOffError.OutsideThisWeek => "Só dá para ver antes como fica a semana atual.",
        DayOffError.RoutineFull =>
            $"Sua rotina já tem {StudyRoutineValidator.MaxEntries} restrições. Remova uma para marcar a folga.",
        _ => throw new ArgumentOutOfRangeException(nameof(error), error, message: null),
    };
}
