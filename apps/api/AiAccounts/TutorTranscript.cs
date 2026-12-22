using System.Text;
using Passway.Api.Tutor;

namespace Passway.Api.AiAccounts;

public static class TutorTranscript
{
    public static string Build(TutorPrompt prompt)
    {
        var transcript = new StringBuilder();
        if (prompt.QuestionContext is not null)
        {
            AppendSection(transcript, "contexto", prompt.QuestionContext);
            transcript.Append('\n');
        }

        if (prompt.History.Count > 0)
        {
            transcript.Append("A conversa anterior é só histórico: não responda a ela de novo.\n\n");
            AppendHistory(transcript, prompt.History);
            transcript.Append('\n');
        }

        transcript.Append("Responda apenas à última mensagem.\n\n");
        AppendSection(transcript, "ultima_mensagem", prompt.Message);
        return transcript.ToString().TrimEnd();
    }

    private static void AppendHistory(StringBuilder transcript, IReadOnlyList<TutorExchange> history)
    {
        transcript.Append("<conversa_anterior>\n");
        foreach (var (message, reply) in history)
        {
            AppendSection(transcript, "mensagem_da_pessoa", message);
            AppendSection(transcript, "sua_resposta", reply);
        }

        transcript.Append("</conversa_anterior>\n");
    }

    private static void AppendSection(StringBuilder transcript, string tag, string text) =>
        transcript.Append('<').Append(tag).Append(">\n").Append(text).Append("\n</").Append(tag).Append(">\n");
}
