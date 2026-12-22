namespace Passway.Api.Tutor;

public abstract record TutorModelEvent;

public sealed record TutorModelText(string Text) : TutorModelEvent;

public sealed record TutorModelUsage(string Model, long InputTokens, long OutputTokens) : TutorModelEvent;
