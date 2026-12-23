using System.Runtime.CompilerServices;
using Passway.Api.Tutor;

namespace Passway.Api.AiAccounts;

internal sealed class SubscriptionTutorModel(IServiceProvider services) : ITutorModel
{
    public async IAsyncEnumerable<TutorModelEvent> ReplyAsync(
        TutorPrompt prompt,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var provider = prompt.Provider ?? throw new TutorModelException(TutorFailure.AccountNotChosen);
        var status = await services
            .GetRequiredKeyedService<IAiAccount>(provider)
            .GetStatusAsync(cancellationToken);
        if (status != AiAccountStatus.Connected)
        {
            throw new TutorModelException(TutorFailure.AccountNotConnected);
        }

        await using var events = services
            .GetRequiredKeyedService<ITutorModel>(provider)
            .ReplyAsync(prompt, cancellationToken)
            .GetAsyncEnumerator(cancellationToken);
        while (await MoveNextAsync(events))
        {
            yield return events.Current;
        }
    }

    private static async Task<bool> MoveNextAsync(IAsyncEnumerator<TutorModelEvent> events)
    {
        try
        {
            return await events.MoveNextAsync();
        }
        catch (CommandNotInstalledException)
        {
            throw new TutorModelException(TutorFailure.AccountNotConnected);
        }
    }
}
