using System.Security.Claims;
using Passway.Data.Entities;

namespace Passway.Api.Auth;

internal static class ClaimsPrincipalExtensions
{
    public static ClaimsPrincipal ToPrincipal(this User user, string scheme) =>
        new(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
            ],
            scheme));

    public static Guid GetUserId(this ClaimsPrincipal principal) =>
        Guid.Parse(principal.GetRequired(ClaimTypes.NameIdentifier));

    public static string GetEmail(this ClaimsPrincipal principal) =>
        principal.GetRequired(ClaimTypes.Email);

    private static string GetRequired(this ClaimsPrincipal principal, string claimType) =>
        principal.FindFirstValue(claimType)
            ?? throw new InvalidOperationException($"Missing claim {claimType}.");
}
