using Microsoft.AspNetCore.Http.HttpResults;

namespace Passway.Api.Tutor;

internal static class TutorProblems
{
    public static ProblemHttpResult Describe(TutorError error, TutorOptions options) => error switch
    {
        TutorError.ExamNoticeRequired => Problem("Escolha um edital antes de tirar dúvidas."),
        TutorError.AnswerRequired => Problem("Responda à questão antes de tirar dúvidas."),
        TutorError.MockExamRunning => Problem("Termine o simulado antes de falar com o assistente."),
        TutorError.MinuteLimit => Problem(
            "Muitas perguntas seguidas. Espere um minuto e tente de novo.",
            StatusCodes.Status429TooManyRequests),
        TutorError.DayLimit => Problem(
            $"Você chegou ao limite de {options.TurnsPerDay} perguntas em 24 horas. Volte mais tarde.",
            StatusCodes.Status429TooManyRequests),
        _ => throw new ArgumentOutOfRangeException(nameof(error), error, message: null),
    };

    private static ProblemHttpResult Problem(string detail, int statusCode = StatusCodes.Status409Conflict) =>
        TypedResults.Problem(detail, statusCode: statusCode);
}
