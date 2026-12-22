namespace Passway.Api.Tutor;

public interface ITutorModel
{
    IAsyncEnumerable<TutorModelEvent> ReplyAsync(TutorPrompt prompt, CancellationToken cancellationToken);
}
