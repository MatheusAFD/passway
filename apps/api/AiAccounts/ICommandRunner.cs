namespace Passway.Api.AiAccounts;

public interface ICommandRunner
{
    IRunningCommand Start(Command command);
}

public interface IRunningCommand : IAsyncDisposable
{
    Task WriteLineAsync(string line, CancellationToken cancellationToken);

    void CloseInput();

    IAsyncEnumerable<string> ReadLinesAsync(CancellationToken cancellationToken);

    Task<int> WaitForExitAsync(CancellationToken cancellationToken);
}

public sealed record Command(string Program, IReadOnlyList<string> Arguments)
{
    public IReadOnlyDictionary<string, string> Environment { get; init; } = new Dictionary<string, string>();
}

public sealed class CommandNotInstalledException(string program) : Exception($"{program} is not installed.");
