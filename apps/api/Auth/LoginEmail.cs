using System.Diagnostics.CodeAnalysis;
using System.Net.Mail;

namespace Passway.Api.Auth;

internal static class LoginEmail
{
    private const int MaxLength = 254;

    public static bool TryNormalize(string input, [NotNullWhen(true)] out string? email)
    {
        var candidate = input.Trim();
        var valid = candidate.Length <= MaxLength
            && MailAddress.TryCreate(candidate, out var address)
            && address.Address == candidate;

        email = valid ? candidate.ToLowerInvariant() : null;
        return valid;
    }
}
