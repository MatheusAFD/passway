using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Passway.Api.Assistant;
using Passway.Api.ExamNoticeUploads;

namespace Passway.Api.Tutor;

internal sealed class SampleTutorModel(TimeProvider clock) : ITutorModel
{
    public const string DayOffMessage = "Quero folga hoje";

    private const string Reply =
        "Esta é uma resposta de exemplo, sem IA de verdade. "
        + "Ela aparece aos poucos para você ver como a tela funciona.\n\n"
        + "Para receber respostas de verdade, ligue a sua assinatura do Claude ou do ChatGPT como o README mostra.";

    private const string DayOffReply =
        "Preparei a folga de hoje. Veja como fica a sua semana e confirme se quiser.\n\n"
        + "Esta é uma resposta de exemplo, sem IA de verdade.";

    private static readonly TimeSpan PauseBetweenWords = TimeSpan.FromMilliseconds(60);

    public async IAsyncEnumerable<TutorModelEvent> ReplyAsync(
        TutorPrompt prompt,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (prompt.CanSearchWeb)
        {
            yield return new TutorModelPages(SampleContests.Pages);
            yield return new TutorModelText(SampleContests.CreateReply(clock.GetSaoPauloToday()));
            yield break;
        }

        if (prompt.Instructions == NoticeComparisonPrompt.Instructions)
        {
            yield return new TutorModelText(SampleNoticeComparison.CreateReply(prompt.Message));
            yield break;
        }

        var dayOffTool = FindDayOffTool(prompt);
        if (dayOffTool is not null)
        {
            await dayOffTool.RunAsync(CreateDayOffInput(), cancellationToken);
        }
        else
        {
            foreach (var tool in prompt.Tools)
            {
                if (tool.Source is { } source)
                {
                    yield return new TutorModelSource(source);
                    await tool.RunAsync(TutorToolInput.Empty, cancellationToken);
                }
            }
        }

        foreach (var word in (dayOffTool is null ? Reply : DayOffReply).Split(' '))
        {
            await Task.Delay(PauseBetweenWords, cancellationToken);
            yield return new TutorModelText($"{word} ");
        }

        yield return new TutorModelUsage("sample", InputTokens: 0, CachedInputTokens: 0, OutputTokens: 0);
    }

    private static TutorTool? FindDayOffTool(TutorPrompt prompt) =>
        prompt.Message.Trim().Equals(DayOffMessage, StringComparison.OrdinalIgnoreCase)
            ? prompt.Tools.SingleOrDefault(tool => tool.Name == AssistantProposalTools.DayOffTool)
            : null;

    private TutorToolInput CreateDayOffInput()
    {
        var today = clock.GetSaoPauloToday()
            .ToString(AssistantProposalTools.DateFormat, CultureInfo.InvariantCulture);
        return new TutorToolInput(new Dictionary<string, JsonElement>
        {
            [AssistantProposalTools.DateParameter] = JsonSerializer.SerializeToElement(today),
        });
    }
}
