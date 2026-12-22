using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Passway.Api.Auth;

namespace Passway.Api.AiAccounts;

internal static class AiAccountEndpoints
{
    public static void MapAiAccounts(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/ai-accounts")
            .WithTags("AiAccounts")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/", GetAsync)
            .WithName("GetAiAccounts");
        group.MapPut("/selected", SelectAsync)
            .WithName("SelectAiAccount")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Ok<AiAccountsResponse>> GetAsync(
        ClaimsPrincipal user,
        AiAccountService accounts,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await accounts.GetAsync(user.GetUserId(), cancellationToken));

    private static async Task<Results<NoContent, ProblemHttpResult>> SelectAsync(
        SelectAiAccountRequest request,
        ClaimsPrincipal user,
        AiAccountService accounts,
        CancellationToken cancellationToken) =>
        await accounts.SelectAsync(user.GetUserId(), request.Provider, cancellationToken)
            ? TypedResults.NoContent()
            : TypedResults.Problem(
                "O uso das suas assinaturas está desligado.",
                statusCode: StatusCodes.Status409Conflict);
}
