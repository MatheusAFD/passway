using Passway.Api.Tutor;

namespace Passway.Api.AiAccounts;

internal sealed class ChatGptTutorModel : ITutorModel
{
    public IAsyncEnumerable<TutorModelEvent> ReplyAsync(TutorPrompt prompt, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
