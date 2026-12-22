namespace Passway.Api.Auth;

public sealed record MagicLinkRequest(string Email);

public sealed record VerifyMagicLinkRequest(string Token);

internal sealed record MeResponse(string Email);
