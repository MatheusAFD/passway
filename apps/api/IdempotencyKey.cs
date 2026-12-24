using Microsoft.AspNetCore.Http.HttpResults;

namespace Passway.Api;

internal static class IdempotencyKey
{
    public const string Header = "Idempotency-Key";

    public static ProblemHttpResult Reused() => TypedResults.Problem(
        "Este envio já foi usado em outro pedido. Atualize a página e tente de novo.",
        statusCode: StatusCodes.Status422UnprocessableEntity);
}
