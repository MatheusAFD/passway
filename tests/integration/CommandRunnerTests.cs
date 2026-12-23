using System.Diagnostics;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Passway.Api.AiAccounts;
using Passway.Api.Tutor;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class CommandRunnerTests(TestContext testContext)
{
    private const string Shell = "/bin/sh";

    private static readonly string[] AllowedVariables =
        ["HOME", "PATH", "USER", "LOGNAME", "LANG", "LC_ALL", "TMPDIR", "SHELL", "TERM"];

    private WebApplicationFactory<Program> _factory = null!;

    private CancellationToken Token => testContext.CancellationToken;

    [TestInitialize]
    public void Start() => _factory = CreateFactory(TimeProvider.System);

    [TestCleanup]
    public async Task StopAsync() => await _factory.DisposeAsync();

    [TestMethod]
    public async Task Start_PassesOnlyTheAllowedVariablesAndTheOnesAskedFor()
    {
        string[] secrets = ["ANTHROPIC_API_KEY", "OPENAI_API_KEY"];
        var original = secrets.Select(Environment.GetEnvironmentVariable).ToArray();
        foreach (var secret in secrets)
        {
            Environment.SetEnvironmentVariable(secret, "made-up");
        }

        try
        {
            await using var running = GetRunner(_factory).Start(new Command("/usr/bin/env", [])
            {
                Environment = new Dictionary<string, string> { ["PASSWAY_TOOLS_TOKEN"] = "asked" },
            });

            var names = (await ReadAsync(running)).Select(line => line.Split('=')[0]).ToList();

            Assert.Contains("PATH", names);
            Assert.Contains("PASSWAY_TOOLS_TOKEN", names);
            Assert.IsEmpty(names.Except([.. AllowedVariables, "PASSWAY_TOOLS_TOKEN"]));
        }
        finally
        {
            foreach (var (secret, value) in secrets.Zip(original))
            {
                Environment.SetEnvironmentVariable(secret, value);
            }
        }
    }

    [TestMethod]
    public async Task Start_ArgumentsReachTheProgramAsWritten()
    {
        const string Tricky = "a b; echo \"$HOME\" 'x' *";
        await using var running = GetRunner(_factory).Start(
            new Command(Shell, ["-c", "printf '%s\\n' \"$1\"", "sh", Tricky]));

        var line = Assert.ContainsSingle(await ReadAsync(running));

        Assert.AreEqual(Tricky, line);
    }

    [TestMethod]
    public async Task Start_WithTheProgramSetElsewhere_RunsThatOne()
    {
        await using var factory = _factory.WithWebHostBuilder(
            builder => builder.UseSetting("Tutor:Programs:codex", Shell));
        await using var running = GetRunner(factory).Start(new Command("codex", ["-c", "echo found"]));

        Assert.AreEqual("found", Assert.ContainsSingle(await ReadAsync(running)));
    }

    [TestMethod]
    public async Task Start_WorksInAnEmptyFolderThatIsRemovedInTheEnd()
    {
        var running = StartScript("pwd -P; ls -A; echo left > file; mkdir folder");
        var folder = Assert.ContainsSingle(await ReadAsync(running));
        await running.WaitForExitAsync(Token);
        Assert.IsTrue(Directory.Exists(folder));

        await running.DisposeAsync();
        await running.DisposeAsync();

        Assert.IsFalse(Directory.Exists(folder));
    }

    [TestMethod]
    public void Start_MissingProgram_SaysItIsNotInstalled()
    {
        var runner = GetRunner(_factory);

        Assert.ThrowsExactly<CommandNotInstalledException>(() => runner.Start(new Command("passway-missing", [])));
    }

    [TestMethod]
    public async Task WriteLine_CarriesTextInUtf8WithoutAByteOrderMark()
    {
        await using var running = StartScript("od -An -tx1 | tr -d ' \\n'; echo");

        await running.WriteLineAsync("é✓", Token);
        running.CloseInput();

        Assert.AreEqual("c3a9e29c930a", Assert.ContainsSingle(await ReadAsync(running)));
    }

    [TestMethod]
    public async Task ReadLines_DeliversEachLineWhileTheProgramStillRuns()
    {
        await using var running = StartScript("while read -r line; do echo \"li: $line\"; done; exit 3");
        await using var lines = running.ReadLinesAsync(Token).GetAsyncEnumerator(Token);

        await running.WriteLineAsync("questão", Token);
        Assert.IsTrue(await lines.MoveNextAsync());
        Assert.AreEqual("li: questão", lines.Current);
        await running.WriteLineAsync("opção", Token);
        Assert.IsTrue(await lines.MoveNextAsync());
        Assert.AreEqual("li: opção", lines.Current);
        running.CloseInput();

        Assert.IsFalse(await lines.MoveNextAsync());
        Assert.AreEqual(3, await running.WaitForExitAsync(Token));
    }

    [TestMethod]
    public async Task ReadLines_ProgramWritesALotOfErrors_DoesNotGetStuck()
    {
        await using var running = StartScript("head -c 1000000 /dev/zero | tr '\\0' x >&2; echo done");

        Assert.AreEqual("done", Assert.ContainsSingle(await ReadAsync(running)));
    }

    [TestMethod]
    public async Task ReadLines_SilentForAMinute_Stops()
    {
        var clock = new ImpatientClock();
        await using var factory = CreateFactory(clock);
        await using var running = GetRunner(factory).Start(new Command(Shell, ["-c", "exec sleep 60"]));

        var exception = await Assert.ThrowsExactlyAsync<TutorModelException>(() => ReadAsync(running));

        Assert.AreEqual(TutorFailure.Interrupted, exception.Failure);
        Assert.AreEqual(TimeSpan.FromMinutes(1), clock.LastWait);
    }

    [TestMethod]
    public async Task Dispose_AfterCancelling_KillsTheProgramAndWhatItStarted()
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(Token);
        var running = StartScript("sh -c 'sleep 60 & echo $!; wait' & echo $!; wait");
        var ids = new List<int>();

        await Assert.ThrowsAsync<OperationCanceledException>(async () =>
        {
            await foreach (var line in running.ReadLinesAsync(stop.Token))
            {
                ids.Add(int.Parse(line, provider: null));
                if (ids.Count == 2)
                {
                    await stop.CancelAsync();
                }
            }
        });
        await running.DisposeAsync();

        Assert.HasCount(2, ids);
        foreach (var id in ids)
        {
            await WaitUntilGoneAsync(id);
        }
    }

    [TestMethod]
    public async Task ApiStops_KillsTheProgramAndWhatItStarted()
    {
        await using var running = StartScript("sleep 60 & echo $!; echo $$; wait");
        await using var lines = running.ReadLinesAsync(Token).GetAsyncEnumerator(Token);
        await lines.MoveNextAsync();
        var childId = int.Parse(lines.Current, provider: null);
        await lines.MoveNextAsync();
        var id = int.Parse(lines.Current, provider: null);

        _factory.Services.GetRequiredService<IHostApplicationLifetime>().StopApplication();

        await WaitUntilGoneAsync(childId);
        await WaitUntilGoneAsync(id);
    }

    private static WebApplicationFactory<Program> CreateFactory(TimeProvider clock) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(Environments.Development);
            builder.UseSetting("Tutor:Provider", "Subscription");
            builder.ConfigureTestServices(services => services.AddSingleton(clock));
        });

    private static ICommandRunner GetRunner(WebApplicationFactory<Program> factory) =>
        factory.Services.GetRequiredService<ICommandRunner>();

    private IRunningCommand StartScript(string script) => GetRunner(_factory).Start(new Command(Shell, ["-c", script]));

    private Task<List<string>> ReadAsync(IRunningCommand running) =>
        running.ReadLinesAsync(Token).ToListAsync(Token).AsTask();

    private async Task WaitUntilGoneAsync(int id)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(Token);
        limit.CancelAfter(TimeSpan.FromSeconds(10));
        while (IsRunning(id))
        {
            await Task.Delay(20, limit.Token);
        }
    }

    private static bool IsRunning(int id)
    {
        try
        {
            using var process = Process.GetProcessById(id);
            return !process.HasExited;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}
