using Passway.Api.AiAccounts;

namespace Passway.Integration.Tests;

public sealed class FakeAiAccount : IAiAccount
{
    public AiAccountStatus Status { get; set; } = AiAccountStatus.Connected;

    public Task<AiAccountStatus> GetStatusAsync(CancellationToken cancellationToken) => Task.FromResult(Status);
}
