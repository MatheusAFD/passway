using Microsoft.AspNetCore.Http.HttpResults;

namespace Passway.Api.Radar;

internal static class RadarProblems
{
    public static ProblemHttpResult Describe(RadarError error, RadarOptions options) =>
        TypedResults.Problem(GetDetail(error, options), statusCode: GetStatusCode(error));

    public static string GetDetail(RadarError error, RadarOptions options) => error switch
    {
        RadarError.DayLimit =>
            $"Você chegou ao limite de {options.SearchesPerDay} buscas em 24 horas. Volte mais tarde.",
        RadarError.AccountNotChosen => "Escolha qual IA vai buscar em \"Conectar IA\" e tente de novo.",
        RadarError.AccountNotConnected =>
            "A IA escolhida não está conectada. Abra \"Conectar IA\", veja o que falta e tente de novo.",
        RadarError.UsageLimit =>
            "Seu plano chegou ao limite de uso. Espere ele renovar ou troque de IA em \"Conectar IA\".",
        RadarError.SearchUnavailable =>
            "A busca na internet só funciona com a sua assinatura do Claude ou do ChatGPT.",
        RadarError.SearchFailed => "A busca parou no meio. Tente de novo.",
        _ => throw new ArgumentOutOfRangeException(nameof(error), error, message: null),
    };

    private static int GetStatusCode(RadarError error) => error switch
    {
        RadarError.DayLimit or RadarError.UsageLimit => StatusCodes.Status429TooManyRequests,
        RadarError.SearchFailed => StatusCodes.Status502BadGateway,
        _ => StatusCodes.Status409Conflict,
    };
}
