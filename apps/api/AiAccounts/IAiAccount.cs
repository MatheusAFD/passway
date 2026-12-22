namespace Passway.Api.AiAccounts;

public interface IAiAccount
{
    Task<AiAccountStatus> GetStatusAsync(CancellationToken cancellationToken);
}
