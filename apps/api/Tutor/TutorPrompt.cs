using Passway.Data.Entities;

namespace Passway.Api.Tutor;

public sealed record TutorPrompt(
    string Instructions,
    string? QuestionContext,
    IReadOnlyList<TutorExchange> History,
    string Message)
{
    public AiProvider? Provider { get; init; }

    public IReadOnlyList<TutorTool> Tools { get; init; } = [];

    public bool CanSearchWeb { get; init; }

    public int? MaxReplyTokens { get; init; }

    public TutorProposals Proposals { get; init; } = new();
}

public sealed record TutorExchange(string Message, string Reply);
