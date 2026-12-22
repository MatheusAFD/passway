using Passway.Domain.Exams;

namespace Passway.Domain.Tests;

[TestClass]
public sealed class CebraspeExamParserTests
{
    private const double Item = 18;
    private const double Paragraph = 29;
    private const double Source = 120;

    [TestMethod]
    public void Parse_QuestionOverSeveralLines_JoinsText()
    {
        var question = Assert.ContainsSingle(Parse(
            "C",
            new(0, "Julgue o item a seguir, a respeito de"),
            new(0, "bicicletas."),
            new(0, "1 A bicicleta tem duas rodas e um aspecto econômico-"),
            new(Item, "financeiro interessante para"),
            new(Item, "a cidade.")).Questions);

        Assert.AreEqual(1, question.Number);
        Assert.AreEqual(QuestionType.TrueFalse, question.Type);
        Assert.AreEqual("Julgue o item a seguir, a respeito de bicicletas.", question.Command);
        Assert.AreEqual(
            "A bicicleta tem duas rodas e um aspecto econômico-financeiro interessante para a cidade.",
            question.Statement);
        Assert.AreEqual("C", question.Answer);
        Assert.IsNull(question.Passage);
        Assert.AreEqual(string.Empty, question.Topic);
    }

    [TestMethod]
    public void Parse_LooseNumberInsideQuestion_StaysInStatement()
    {
        var questions = Parse(
            "CE",
            new(0, "Julgue os itens."),
            new(0, "1 O prazo máximo é de"),
            new(Item, "2 anos."),
            new(0, "2 O prazo pode mudar.")).Questions;

        CollectionAssert.AreEqual(
            new[] { "O prazo máximo é de 2 anos.", "O prazo pode mudar." },
            questions.Select(question => question.Statement).ToArray());
    }

    [TestMethod]
    public void Parse_NumberOutOfSequenceOnMargin_IsNotAQuestion()
    {
        var questions = Parse(
            "CE",
            new(0, "Julgue os itens."),
            new(0, "1 Primeiro."),
            new(0, "24 horas depois, o serviço voltou. Julgue o próximo item."),
            new(0, "2 Segundo.")).Questions;

        Assert.HasCount(2, questions);
        Assert.AreEqual("24 horas depois, o serviço voltou. Julgue o próximo item.", questions[1].Command);
    }

    [TestMethod]
    public void Parse_SeveralQuestionsUnderCommand_ShareCommand()
    {
        var questions = Parse(
            "CEC",
            new(0, "Julgue os itens sobre rios."),
            new(0, "1 Primeiro."),
            new(0, "2 Segundo."),
            new(0, "Com relação a lagos, julgue o item."),
            new(0, "3 Terceiro.")).Questions;

        CollectionAssert.AreEqual(
            new[]
            {
                "Julgue os itens sobre rios.",
                "Julgue os itens sobre rios.",
                "Com relação a lagos, julgue o item.",
            },
            questions.Select(question => question.Command).ToArray());
    }

    [TestMethod]
    public void Parse_PassageBeforeCommand_KeepsParagraphsAndSource()
    {
        var exam = Parse(
            "CE",
            new(Paragraph, "O rio corre para o mar. Muita gente"),
            new(0, "mora perto dele."),
            new(Paragraph, "Outros vivem longe."),
            new(Source, "Fulano de Tal. Rios (com adaptações)."),
            new(0, "Julgue os itens, com base nas ideias"),
            new(0, "do texto precedente."),
            new(0, "1 O rio corre."),
            new(0, "2 O rio para."));

        var passage = Assert.ContainsSingle(exam.Passages);
        Assert.AreEqual(
            "O rio corre para o mar. Muita gente mora perto dele.\n\nOutros vivem longe.\n\nFulano de Tal. Rios (com adaptações).",
            passage.Text);
        Assert.IsTrue(exam.Questions.All(question => question.Passage == passage.Key));
        Assert.AreEqual("Julgue os itens, com base nas ideias do texto precedente.", exam.Questions[0].Command);
    }

    [TestMethod]
    public void Parse_LaterCommandAboutText_ReusesLastPassage()
    {
        var questions = Parse(
            "CEC",
            new(Paragraph, "O rio corre."),
            new(0, "Julgue o item, sobre as ideias do texto."),
            new(0, "1 Primeiro."),
            new(0, "No que se refere a aspectos linguísticos do texto, julgue o item."),
            new(0, "2 Segundo."),
            new(0, "Tendo por base o texto da Constituição Federal, julgue o item."),
            new(0, "3 Terceiro.")).Questions;

        Assert.IsNotNull(questions[0].Passage);
        Assert.AreEqual(questions[0].Passage, questions[1].Passage);
        Assert.IsNull(questions[2].Passage);
    }

    [TestMethod]
    public void Parse_CommandNamesAnEarlierText_UsesThatPassage()
    {
        var questions = Parse(
            "CEC",
            new(0, "Texto 1A1"),
            new(Paragraph, "Primeiro texto."),
            new(0, "Julgue o item, sobre o texto 1A1."),
            new(0, "1 Um."),
            new(0, "Texto 1A2"),
            new(Paragraph, "Segundo texto."),
            new(0, "Julgue o item, sobre o texto 1A2."),
            new(0, "2 Dois."),
            new(0, "Ainda sobre o texto 1A1, julgue o item."),
            new(0, "3 Três.")).Questions;

        Assert.AreNotEqual(questions[0].Passage, questions[1].Passage);
        Assert.AreEqual(questions[0].Passage, questions[2].Passage);
    }

    [TestMethod]
    public void Parse_SituationInsideCommandGroup_BecomesPassage()
    {
        var exam = Parse(
            "C",
            new(Paragraph, "João comprou um carro usado e"),
            new(0, "não recebeu o documento."),
            new(0, "Com base nessa situação hipotética, julgue o item."),
            new(0, "1 João pode reclamar."));

        Assert.AreEqual(
            "João comprou um carro usado e não recebeu o documento.",
            Assert.ContainsSingle(exam.Passages).Text);
        Assert.AreEqual("Com base nessa situação hipotética, julgue o item.", exam.Questions[0].Command);
    }

    [TestMethod]
    public void Parse_EnglishCommand_IsRecognized()
    {
        var exam = Parse(
            "C",
            new(Paragraph, "The river runs."),
            new(0, "Based on the text, judge the following item."),
            new(0, "1 The river stops."));

        Assert.AreEqual("The river runs.", Assert.ContainsSingle(exam.Passages).Text);
        Assert.AreEqual("Based on the text, judge the following item.", exam.Questions[0].Command);
    }

    [TestMethod]
    public void Parse_HeadersInstructionsAndHeadings_AreIgnored()
    {
        var exam = Parse(
            "CE",
            new(0, "• Cada um dos itens está vinculado ao comando. Julgue com calma."),
            new(150, "-- PROVAS OBJETIVAS --"),
            new(150, "-- CONHECIMENTOS BÁSICOS --"),
            new(70, "LÍNGUA PORTUGUESA"),
            new(0, "Julgue os itens."),
            new(0, "1 Primeiro começa"),
            new(100, "CEBRASPE – ÓRGÃO – Edital: 2027"),
            new(Item, "e termina."),
            new(0, "Espaço livre"),
            new(0, "2 Segundo."));

        Assert.IsEmpty(exam.Passages);
        Assert.AreEqual("Julgue os itens.", exam.Questions[0].Command);
        CollectionAssert.AreEqual(
            new[] { "Primeiro começa e termina.", "Segundo." },
            exam.Questions.Select(question => question.Statement).ToArray());
    }

    [TestMethod]
    public void Parse_VoidedAnswer_HasNoAnswer()
    {
        var question = Assert.ContainsSingle(
            Parse("X", new(0, "Julgue o item."), new(0, "1 Anulado.")).Questions);

        Assert.IsTrue(question.IsVoided);
        Assert.IsNull(question.Answer);
    }

    [TestMethod]
    public void Parse_QuestionNotFound_Throws()
    {
        var exception = Assert.ThrowsExactly<InvalidDataException>(
            () => Parse("CE", new(0, "Julgue os itens."), new(0, "1 Primeiro.")));

        Assert.AreEqual("não achei a questão 2 na prova", exception.Message);
    }

    [TestMethod]
    public void Parse_SecondBooklet_StartsAtItsFirstNumber()
    {
        var exam = CebraspeExamParser.Parse(
            [new(0, "Julgue o item."), new(0, "51 Primeiro.")],
            new Dictionary<int, string> { [51] = "C" });

        Assert.AreEqual(51, Assert.ContainsSingle(exam.Questions).Number);
    }

    private static ParsedExam Parse(string answers, params TextLine[] lines) => CebraspeExamParser.Parse(
        lines,
        answers.Index().ToDictionary(answer => answer.Index + 1, answer => answer.Item.ToString()));
}
