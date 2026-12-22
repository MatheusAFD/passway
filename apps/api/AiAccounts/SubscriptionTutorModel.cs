using Passway.Api.Tutor;

namespace Passway.Api.AiAccounts;

internal sealed class SubscriptionTutorModel : ITutorModel
{
    public IAsyncEnumerable<TutorModelEvent> ReplyAsync(TutorPrompt prompt, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
