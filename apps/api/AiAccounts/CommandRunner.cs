using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using Microsoft.Extensions.Options;
using Passway.Api.Tutor;

namespace Passway.Api.AiAccounts;

internal sealed class CommandRunner(
    TimeProvider clock,
    IOptions<TutorOptions> options,
    IHostApplicationLifetime lifetime) : ICommandRunner
{
    private const string FolderPrefix = "passway-";

    private const int FileNotFound = 2;

    private static readonly string[] AllowedVariables =
        ["HOME", "PATH", "USER", "LOGNAME", "LANG", "LC_ALL", "TMPDIR", "SHELL", "TERM"];

    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);

    public IRunningCommand Start(Command command)
    {
        var folder = Directory.CreateTempSubdirectory(FolderPrefix);
        try
        {
            return new RunningCommand(
                Process.Start(Describe(command, folder))!,
                folder,
                clock,
                lifetime.ApplicationStopping);
        }
        catch (Win32Exception exception)
        {
            folder.Delete(recursive: true);
            if (exception.NativeErrorCode == FileNotFound)
            {
                throw new CommandNotInstalledException(command.Program);
            }

            throw;
        }
    }

    private string FindProgram(string program) => options.Value.Programs.GetValueOrDefault(program, program);

    private ProcessStartInfo Describe(Command command, DirectoryInfo folder)
    {
        var start = new ProcessStartInfo(FindProgram(command.Program), command.Arguments)
        {
            WorkingDirectory = folder.FullName,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = Utf8,
            StandardOutputEncoding = Utf8,
            StandardErrorEncoding = Utf8,
        };
        start.Environment.Clear();
        foreach (var name in AllowedVariables)
        {
            if (Environment.GetEnvironmentVariable(name) is { } value)
            {
                start.Environment[name] = value;
            }
        }

        foreach (var (name, value) in command.Environment)
        {
            start.Environment[name] = value;
        }

        return start;
    }

    private sealed class RunningCommand : IRunningCommand
    {
        private static readonly TimeSpan MaxSilence = TimeSpan.FromMinutes(1);

        private readonly Process _process;

        private readonly DirectoryInfo _folder;

        private readonly TimeProvider _clock;

        private readonly CancellationTokenSource _closing = new();

        private readonly Task _discardingErrors;

        private readonly CancellationTokenRegistration _stopping;

        private bool _isDisposed;

        public RunningCommand(
            Process process,
            DirectoryInfo folder,
            TimeProvider clock,
            CancellationToken stoppingToken)
        {
            _process = process;
            _folder = folder;
            _clock = clock;
            _discardingErrors = process.StandardError.BaseStream.CopyToAsync(Stream.Null, _closing.Token);
            _stopping = stoppingToken.Register(Kill);
        }

        public async Task WriteLineAsync(string line, CancellationToken cancellationToken)
        {
            await _process.StandardInput.WriteLineAsync(line.AsMemory(), cancellationToken);
            await _process.StandardInput.FlushAsync(cancellationToken);
        }

        public void CloseInput() => _process.StandardInput.Close();

        public async IAsyncEnumerable<string> ReadLinesAsync(
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            while (await ReadLineAsync(cancellationToken) is { } line)
            {
                yield return line;
            }
        }

        public async Task<int> WaitForExitAsync(CancellationToken cancellationToken)
        {
            await _process.WaitForExitAsync(cancellationToken);
            return _process.ExitCode;
        }

        public async ValueTask DisposeAsync()
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;
            await _stopping.DisposeAsync();
            try
            {
                Kill();
                await _process.WaitForExitAsync(CancellationToken.None);
            }
            finally
            {
                await _closing.CancelAsync();
                await _discardingErrors.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
                await _process.StandardInput.BaseStream.DisposeAsync();
                _process.StandardOutput.Dispose();
                _process.StandardError.Dispose();
                _process.Dispose();
                _closing.Dispose();
                TryDelete(_folder);
            }
        }

        private void Kill() => _process.Kill(entireProcessTree: true);

        private async Task<string?> ReadLineAsync(CancellationToken cancellationToken)
        {
            try
            {
                return await _process.StandardOutput
                    .ReadLineAsync(cancellationToken)
                    .AsTask()
                    .WaitAsync(MaxSilence, _clock, cancellationToken);
            }
            catch (TimeoutException)
            {
                throw new TutorModelException(TutorFailure.Interrupted);
            }
        }

        private static bool TryDelete(DirectoryInfo folder)
        {
            try
            {
                folder.Delete(recursive: true);
                return true;
            }
            catch (IOException)
            {
                return false;
            }
        }
    }
}
