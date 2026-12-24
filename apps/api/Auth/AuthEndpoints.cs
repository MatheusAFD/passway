using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Passway.Api.Auth;

internal static class AuthEndpoints
{
    public static void MapAuth(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Auth");

        group.MapPost("/magic-link", RequestLinkAsync)
            .AllowAnonymous()
            .RequireRateLimiting(AuthExtensions.RateLimitPolicy)
            .WithName("RequestMagicLink")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
        group.MapPost("/magic-link/verify", VerifyAsync)
            .AllowAnonymous()
            .RequireRateLimiting(AuthExtensions.RateLimitPolicy)
            .WithName("VerifyMagicLink")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        group.MapGet("/me", GetMe)
            .RequireAuthorization()
            .WithName("GetMe")
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        group.MapPost("/logout", (Delegate)LogoutAsync).AllowAnonymous().WithName("Logout");
    }

    private static async Task<Results<Accepted, ProblemHttpResult>> RequestLinkAsync(
        MagicLinkRequest request,
        MagicLinkService magicLinks,
        CancellationToken cancellationToken)
    {
        if (!LoginEmail.TryNormalize(request.Email, out var email))
        {
            return TypedResults.Problem("E-mail inválido.", statusCode: StatusCodes.Status400BadRequest);
        }

        return await magicLinks.SendAsync(email, cancellationToken)
            ? TypedResults.Accepted(uri: (string?)null)
            : TypedResults.Problem(
                "Não deu para enviar o e-mail agora. Tente de novo em instantes.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> VerifyAsync(
        VerifyMagicLinkRequest request,
        MagicLinkService magicLinks,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var user = await magicLinks.ConsumeAsync(request.Token, cancellationToken);
        if (user is null)
        {
            return TypedResults.Problem(
                "Este link venceu ou já foi usado.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        const string scheme = CookieAuthenticationDefaults.AuthenticationScheme;
        await context.SignInAsync(
            scheme,
            user.ToPrincipal(scheme),
            new AuthenticationProperties { IsPersistent = true });
        return TypedResults.NoContent();
    }

    private static Ok<MeResponse> GetMe(ClaimsPrincipal user) =>
        TypedResults.Ok(new MeResponse(user.GetEmail()));

    private static async Task<NoContent> LogoutAsync(HttpContext context)
    {
        await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return TypedResults.NoContent();
    }
}
