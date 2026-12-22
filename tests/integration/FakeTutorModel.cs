using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Passway.Api.Tutor;

namespace Passway.Integration.Tests;

public sealed class FakeTutorModel : ITutorModel
{
    private readonly ConcurrentQueue<TutorPrompt> _prompts = new();

    private readonly TaskCompletionSource _cancelled = new();

    public IReadOnlyCollection<TutorPrompt> Prompts => _prompts;

    public IReadOnlyList<string> Pieces { get; set; } = ["O item troca ", "a regra pela exceção."];

    public Exception? Failure { get; set; }

    public bool NeverEnds { get; set; }

    public Task Cancelled => _cancelled.Task;

    public async IAsyncEnumerable<TutorModelEvent> ReplyAsync(
        TutorPrompt prompt,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using var registration = cancellationToken.Register(() => _cancelled.TrySetResult());
        _prompts.Enqueue(prompt);
        foreach (var piece in Pieces)
        {
            yield return new TutorModelText(piece);
        }

        if (NeverEnds)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }

        yield return new TutorModelUsage("fake-model", InputTokens: 900, OutputTokens: 120);
        if (Failure is not null)
        {
            throw Failure;
        }
    }
}
