using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Passway.Api.Tutor;
using Passway.Data;
using Passway.Data.Entities;

namespace Passway.Api.AiAccounts;

internal sealed class AiAccountService(
    AppDbContext db,
    IServiceProvider services,
    IOptions<TutorOptions> options)
{
    private bool IsEnabled => options.Value.Provider == TutorProvider.Subscription;

    public async Task<AiAccountsResponse> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (!IsEnabled)
        {
            return new AiAccountsResponse(IsEnabled: false, Selected: null, Accounts: []);
        }

        var selected = await db.Users
            .Where(user => user.Id == userId)
            .Select(user => user.AiProvider)
            .SingleAsync(cancellationToken);
        var accounts = await Task.WhenAll(Enum.GetValues<AiProvider>().Select(async provider =>
            new AiAccountResponse(
                provider,
                await services.GetRequiredKeyedService<IAiAccount>(provider).GetStatusAsync(cancellationToken))));
        return new AiAccountsResponse(IsEnabled: true, selected, accounts);
    }

    public async Task<bool> SelectAsync(Guid userId, AiProvider provider, CancellationToken cancellationToken)
    {
        if (!IsEnabled)
        {
            return false;
        }

        await db.Users
            .Where(user => user.Id == userId)
            .ExecuteUpdateAsync(
                user => user.SetProperty(user => user.AiProvider, provider),
                cancellationToken);
        return true;
    }
}
