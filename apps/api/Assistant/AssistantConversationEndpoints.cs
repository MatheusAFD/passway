using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Passway.Api.Auth;
using Passway.Api.Tutor;

namespace Passway.Api.Assistant;

internal static class AssistantConversationEndpoints
{
    public static void MapAssistantConversations(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/assistant/conversations")
            .WithTags("Assistant")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/", ListAsync).WithName("ListAssistantConversations");
        group.MapGet("/{id:guid}", GetAsync)
            .WithName("GetAssistantConversation")
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<Ok<IReadOnlyList<AssistantConversationResponse>>> ListAsync(
        ClaimsPrincipal user,
        AssistantConversationService conversations,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await conversations.ListAsync(user.GetUserId(), cancellationToken));

    private static async Task<Results<Ok<IReadOnlyList<TutorTurnResponse>>, NotFound>> GetAsync(
        Guid id,
        ClaimsPrincipal user,
        AssistantConversationService conversations,
        CancellationToken cancellationToken) =>
        await conversations.GetTurnsAsync(user.GetUserId(), id, cancellationToken) is { } turns
            ? TypedResults.Ok(turns)
            : TypedResults.NotFound();
}
