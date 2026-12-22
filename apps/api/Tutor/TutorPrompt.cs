namespace Passway.Api.Tutor;

public sealed record TutorPrompt(
    string Instructions,
    string? QuestionContext,
    IReadOnlyList<TutorExchange> History,
    string Message)
{
    public Guid UserId { get; init; }

    public IReadOnlyList<TutorTool> Tools { get; init; } = [];
}

public sealed record TutorExchange(string Message, string Reply);
