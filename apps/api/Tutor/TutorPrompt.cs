namespace Passway.Api.Tutor;

public sealed record TutorPrompt(
    string Instructions,
    string QuestionContext,
    IReadOnlyList<TutorExchange> History,
    string Message);

public sealed record TutorExchange(string Message, string Reply);
