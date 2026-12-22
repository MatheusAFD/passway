namespace Passway.Api.Auth;

internal sealed class AuthOptions
{
    public const string Section = "Auth";

    public string WebBaseUrl { get; init; } = string.Empty;

    public int RequestsPerMinute { get; init; } = 10;
}
