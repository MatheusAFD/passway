using Passway.Api.AiAccounts;
using Passway.Api.Tutor;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class TutorTranscriptTests
{
    [TestMethod]
    public void Build_WithContextAndHistory_PutsEverythingInOrder()
    {
        var prompt = new TutorPrompt(
            "Instruções",
            "<questao>Enunciado</questao>",
            [new("Primeira pergunta", "Primeira resposta"), new("Segunda pergunta", "Segunda resposta")],
            "Terceira pergunta");

        var transcript = TutorTranscript.Build(prompt);

        Assert.AreEqual(
            """
            <contexto>
            <questao>Enunciado</questao>
            </contexto>

            A conversa anterior é só histórico: não responda a ela de novo.

            <conversa_anterior>
            <mensagem_da_pessoa>
            Primeira pergunta
            </mensagem_da_pessoa>
            <sua_resposta>
            Primeira resposta
            </sua_resposta>
            <mensagem_da_pessoa>
            Segunda pergunta
            </mensagem_da_pessoa>
            <sua_resposta>
            Segunda resposta
            </sua_resposta>
            </conversa_anterior>

            Responda apenas à última mensagem.

            <ultima_mensagem>
            Terceira pergunta
            </ultima_mensagem>
            """,
            transcript);
    }

    [TestMethod]
    public void Build_FirstMessageWithoutContext_HasOnlyTheMessage()
    {
        var transcript = TutorTranscript.Build(new TutorPrompt("Instruções", QuestionContext: null, [], "Oi"));

        Assert.AreEqual(
            """
            Responda apenas à última mensagem.

            <ultima_mensagem>
            Oi
            </ultima_mensagem>
            """,
            transcript);
    }

    [TestMethod]
    public void Build_LeavesTheInstructionsOut()
    {
        var transcript = TutorTranscript.Build(new TutorPrompt("Regras do tutor", "Questão", [], "Oi"));

        Assert.DoesNotContain("Regras do tutor", transcript);
    }
}
