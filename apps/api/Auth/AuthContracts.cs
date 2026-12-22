namespace Passway.Api.Auth;

internal sealed record MagicLinkRequest(string Email);

internal sealed record VerifyMagicLinkRequest(string Token);

internal sealed record MeResponse(string Email);
