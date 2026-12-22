namespace Passway.Api.AiAccounts;

internal sealed class ChatGptAccount(ICommandRunner commands) : IAiAccount
{
    public async Task<AiAccountStatus> GetStatusAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var codex = await CodexAppServer.StartAsync(commands, toolsToken: null, cancellationToken);
            return await codex.ReadAccountStatusAsync();
        }
        catch (CommandNotInstalledException)
        {
            return AiAccountStatus.NotInstalled;
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return AiAccountStatus.SignedOut;
        }
    }
}
