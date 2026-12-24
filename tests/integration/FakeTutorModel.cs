using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Passway.Api.Tutor;

namespace Passway.Integration.Tests;

public sealed class FakeTutorModel : ITutorModel
{
    private readonly ConcurrentQueue<TutorPrompt> _prompts = new();

    private readonly ConcurrentQueue<string> _toolResults = new();

    private readonly TaskCompletionSource _cancelled = new();

    public IReadOnlyCollection<TutorPrompt> Prompts => _prompts;

    public IReadOnlyList<string> Pieces { get; set; } = ["O item troca ", "a regra pela exceção."];

    public IReadOnlyList<ToolCall> ToolCalls { get; set; } = [];

    public IReadOnlyList<string> ToolResults => [.. _toolResults];

    public IReadOnlyList<string> FoundPages { get; set; } = [];

    public string SearchReply { get; set; } = """{"contests":[]}""";

    public Exception? Failure { get; set; }

    public bool NeverEnds { get; set; }

    public Func<Task>? BeforeReply { get; set; }

    public Task Cancelled => _cancelled.Task;

    public async IAsyncEnumerable<TutorModelEvent> ReplyAsync(
        TutorPrompt prompt,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using var registration = cancellationToken.Register(() => _cancelled.TrySetResult());
        _prompts.Enqueue(prompt);
        await (BeforeReply?.Invoke() ?? Task.CompletedTask);
        if (prompt.CanSearchWeb)
        {
            yield return new TutorModelPages(FoundPages);
        }

        foreach (var (name, input) in prompt.CanSearchWeb ? [] : ToolCalls)
        {
            var tool = prompt.Tools.Single(tool => tool.Name == name);
            if (tool.Source is { } source)
            {
                yield return new TutorModelSource(source);
            }

            var values = JsonSerializer.SerializeToElement(input ?? new { })
                .EnumerateObject()
                .ToDictionary(property => property.Name, property => property.Value);
            _toolResults.Enqueue(await tool.RunAsync(new TutorToolInput(values), cancellationToken));
        }

        foreach (var piece in prompt.CanSearchWeb ? [SearchReply] : Pieces)
        {
            yield return new TutorModelText(piece);
        }

        if (NeverEnds)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }

        yield return new TutorModelUsage("fake-model", InputTokens: 900, CachedInputTokens: 700, OutputTokens: 120);
        if (Failure is not null)
        {
            throw Failure;
        }
    }

    public sealed record ToolCall(string Name, object? Input = null);
}
