using Passway.Api.AiAccounts;

namespace Passway.Integration.Tests;

public sealed class UninstalledCommandRunner : ICommandRunner
{
    public IRunningCommand Start(Command command) => throw new CommandNotInstalledException(command.Program);
}
