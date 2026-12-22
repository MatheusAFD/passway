namespace Passway.Api.AiAccounts;

internal sealed class ChatGptAccount(ICommandRunner commands) : IAiAccount
{
    public Task<AiAccountStatus> GetStatusAsync(CancellationToken cancellationToken) =>
        throw new NotImplementedException($"{commands}");
}
