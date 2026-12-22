using System.Diagnostics.CodeAnalysis;
using System.Net.Mail;
using Passway.Data.Entities;

namespace Passway.Api.Auth;

internal static class LoginEmail
{
    public static bool TryNormalize(string input, [NotNullWhen(true)] out string? email)
    {
        var candidate = input.Trim();
        var isValid = candidate.Length <= User.EmailMaxLength
            && MailAddress.TryCreate(candidate, out var address)
            && address.Address == candidate;

        email = isValid ? candidate.ToLowerInvariant() : null;
        return isValid;
    }
}
