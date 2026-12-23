using Passway.Data.Entities;

namespace Passway.Api.Tutor;

public abstract record TutorModelEvent;

public sealed record TutorModelText(string Text) : TutorModelEvent;

public sealed record TutorModelSource(TutorSource Source) : TutorModelEvent;

public sealed record TutorModelPages(IReadOnlyList<string> Urls) : TutorModelEvent;

public sealed record TutorModelUsage(string Model, long InputTokens, long CachedInputTokens, long OutputTokens)
    : TutorModelEvent;
