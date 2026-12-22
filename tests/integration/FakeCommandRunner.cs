using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Passway.Api.AiAccounts;

namespace Passway.Integration.Tests;

public sealed class FakeCommandRunner(params string[] output) : ICommandRunner
{
    public const string Model = "claude-sonnet-5-6";

    public const string ToolsUrl = "http://localhost:4000/mcp/tutor";

    private readonly List<FakeRunningCommand> _started = [];

    public IReadOnlyList<FakeRunningCommand> Started => _started;

    public int ExitCode { get; init; }

    public bool IsInstalled { get; init; } = true;

    public bool NeverEnds { get; init; }

    public IRunningCommand Start(Command command)
    {
        if (!IsInstalled)
        {
            throw new CommandNotInstalledException(command.Program);
        }

        var running = new FakeRunningCommand(command, output, ExitCode, NeverEnds);
        _started.Add(running);
        return running;
    }

    public WebApplicationFactory<Program> CreateApi(WebApplicationFactory<Program> factory) =>
        factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(Environments.Development);
            builder.UseSetting("ConnectionStrings:Default", "Host=localhost;Database=never-opened");
            builder.UseSetting("Tutor:Provider", "Subscription");
            builder.UseSetting("Tutor:Model", Model);
            builder.UseSetting("Tutor:ToolsUrl", ToolsUrl);
            builder.ConfigureTestServices(services => services.AddSingleton<ICommandRunner>(this));
        });
}

public sealed class FakeRunningCommand(Command command, IReadOnlyList<string> output, int exitCode, bool neverEnds)
    : IRunningCommand
{
    private readonly List<string> _input = [];

    public Command Command => command;

    public IReadOnlyList<string> Input => _input;

    public bool IsInputClosed { get; private set; }

    public bool IsDisposed { get; private set; }

    public Task WriteLineAsync(string line, CancellationToken cancellationToken)
    {
        _input.Add(line);
        return Task.CompletedTask;
    }

    public void CloseInput() => IsInputClosed = true;

    public async IAsyncEnumerable<string> ReadLinesAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        foreach (var line in output)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return line;
        }

        if (neverEnds)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }
    }

    public Task<int> WaitForExitAsync(CancellationToken cancellationToken) => Task.FromResult(exitCode);

    public ValueTask DisposeAsync()
    {
        IsDisposed = true;
        return ValueTask.CompletedTask;
    }
}
