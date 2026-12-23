using System.Runtime.CompilerServices;

namespace Passway.Api.Tutor;

internal sealed class SampleTutorModel : ITutorModel
{
    private const string Reply =
        "Esta é uma resposta de exemplo, sem IA de verdade. "
        + "Ela aparece aos poucos para você ver como a tela funciona.\n\n"
        + "Para receber respostas de verdade, ligue a sua assinatura do Claude ou do ChatGPT como o README mostra.";

    private static readonly TimeSpan PauseBetweenWords = TimeSpan.FromMilliseconds(60);

    public async IAsyncEnumerable<TutorModelEvent> ReplyAsync(
        TutorPrompt prompt,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        foreach (var tool in prompt.Tools)
        {
            yield return new TutorModelSource(tool.Source);
            await tool.RunAsync(TutorToolInput.Empty, cancellationToken);
        }

        foreach (var word in Reply.Split(' '))
        {
            await Task.Delay(PauseBetweenWords, cancellationToken);
            yield return new TutorModelText($"{word} ");
        }

        yield return new TutorModelUsage("sample", InputTokens: 0, CachedInputTokens: 0, OutputTokens: 0);
    }
}
