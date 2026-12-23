namespace Passway.Api.Assistant;

internal sealed record AssistantConversationResponse(
    Guid Id,
    string Opening,
    int MessageCount,
    DateTimeOffset LastAskedAt);
