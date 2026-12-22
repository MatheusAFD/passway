namespace Passway.Api.AiAccounts;

internal sealed class ClaudeAccount(ICommandRunner commands) : IAiAccount
{
    public Task<AiAccountStatus> GetStatusAsync(CancellationToken cancellationToken) =>
        throw new NotImplementedException($"{commands}");
}
