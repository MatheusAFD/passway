using Passway.Domain.Exams;
using Passway.Domain.Import;

namespace Passway.Domain.Tests;

[TestClass]
public sealed class ExamFileValidatorTests
{
    private static readonly IReadOnlyList<CatalogSubject> Catalog =
        [new("portugues", "Língua Portuguesa", [new("crase", "Crase")])];

    private static readonly QuestionFile Valid = new(
        1,
        QuestionType.TrueFalse,
        Command: "Julgue o item.",
        Statement: "Enunciado.",
        Options: [],
        Answer: "C",
        IsVoided: false,
        Passage: null,
        Topic: "crase",
        UnusableReason: null);

    private static readonly QuestionFile ValidMultipleChoice = Valid with
    {
        Type = QuestionType.MultipleChoice,
        Options = [new("A", "Um"), new("B", "Dois")],
        Answer = "B",
    };

    [TestMethod]
    public void Validate_ValidQuestions_ReturnsNoErrors()
    {
        Assert.IsEmpty(Validate(Valid, ValidMultipleChoice with { Number = 2 }));
    }

    [TestMethod]
    public void Validate_FirstNumberAboveOne_ReturnsNoErrors()
    {
        Assert.IsEmpty(Validate(Valid with { Number = 51 }, Valid with { Number = 52 }));
    }

    [TestMethod]
    public void Validate_VoidedWithoutAnswer_ReturnsNoErrors()
    {
        Assert.IsEmpty(Validate(Valid with { Answer = null, IsVoided = true }));
    }

    [TestMethod]
    public void Validate_BlankMetadata_ReturnsOneErrorPerField()
    {
        var file = File(Valid) with { Organization = "", Position = " ", Year = 0, SourceUrl = "" };

        CollectionAssert.AreEqual(
            new[] { "prova: falta o órgão", "prova: falta o cargo", "prova: falta o endereço da fonte", "prova: falta o ano" },
            ExamFileValidator.Validate(file, Catalog).ToArray());
    }

    [TestMethod]
    public void Validate_NoQuestions_ReturnsError() => AssertSingleError("prova: não tem questões", []);

    [TestMethod]
    [DataRow("", "prova: questão 1 está sem assunto")]
    [DataRow("craze", "prova: questão 1 usa o assunto \"craze\", que não existe no catálogo")]
    public void Validate_InvalidTopic_ReturnsError(string topic, string expected) =>
        AssertSingleError(expected, Valid with { Topic = topic });

    [TestMethod]
    [DataRow(null, "prova: questão 1 está sem gabarito")]
    [DataRow("B", "prova: questão 1 tem gabarito \"B\", que não é uma das opções")]
    public void Validate_InvalidAnswer_ReturnsError(string? answer, string expected) =>
        AssertSingleError(expected, Valid with { Answer = answer });

    [TestMethod]
    public void Validate_MultipleChoiceAnswerWithoutOption_ReturnsError() =>
        AssertSingleError(
            "prova: questão 1 tem gabarito \"C\", que não é uma das opções",
            ValidMultipleChoice with { Answer = "C" });

    [TestMethod]
    public void Validate_MultipleChoiceWithOneOption_ReturnsError() =>
        AssertSingleError(
            "prova: questão 1 precisa de ao menos duas opções",
            ValidMultipleChoice with { Options = [new("B", "Dois")] });

    [TestMethod]
    public void Validate_RepeatedOption_ReturnsError() =>
        AssertSingleError(
            "prova: questão 1 repete uma opção",
            ValidMultipleChoice with { Options = [new("B", "Um"), new("B", "Dois")] });

    [TestMethod]
    public void Validate_BlankStatement_ReturnsError() =>
        AssertSingleError("prova: questão 1 está sem enunciado", Valid with { Statement = "" });

    [TestMethod]
    public void Validate_UnknownPassage_ReturnsError() =>
        AssertSingleError("prova: questão 1 usa o texto \"9\", que não existe na prova", Valid with { Passage = "9" });

    [TestMethod]
    public void Validate_RepeatedPassage_ReturnsError()
    {
        var file = File(Valid) with { Passages = [new("1", "Um"), new("1", "Dois")] };

        Assert.AreEqual(
            "prova: texto \"1\" aparece mais de uma vez",
            Assert.ContainsSingle(ExamFileValidator.Validate(file, Catalog)));
    }

    [TestMethod]
    public void Validate_RepeatedNumber_ReturnsError() =>
        AssertSingleError("prova: questão 1 aparece mais de uma vez", Valid, Valid);

    [TestMethod]
    public void Validate_MissingNumber_ReturnsError() =>
        AssertSingleError("prova: falta a questão 2", Valid, Valid with { Number = 3 });

    private static void AssertSingleError(string expected, params QuestionFile[] questions) =>
        Assert.AreEqual(expected, Assert.ContainsSingle(Validate(questions)));

    private static IReadOnlyList<string> Validate(params QuestionFile[] questions) =>
        ExamFileValidator.Validate(File(questions), Catalog);

    private static ExamFile File(params QuestionFile[] questions) =>
        new("prova", "Cebraspe", "Órgão", "Técnico", 2027, "https://example.com/prova.pdf", [], questions);
}
