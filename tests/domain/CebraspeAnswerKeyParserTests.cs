using Passway.Domain.Exams;

namespace Passway.Domain.Tests;

[TestClass]
public sealed class CebraspeAnswerKeyParserTests
{
    [TestMethod]
    public void Parse_TwoColumns_ReadsAnswersAndIgnoresPadding()
    {
        var answers = Parse(
            "CARGO 9: TÉCNICO",
            "Aplicação: 01/06/2025",
            "0",
            "Obs.: ( X ) item anulado.",
            "Item 51 52 53",
            "Gabarito E C X",
            "0 0 0",
            "0 0 0",
            "54 55 0",
            "C E 0");

        CollectionAssert.AreEqual(
            new[] { "51E", "52C", "53X", "54C", "55E" },
            answers.OrderBy(answer => answer.Key).Select(answer => $"{answer.Key}{answer.Value}").ToArray());
    }

    [TestMethod]
    public void Parse_FewerAnswersThanNumbers_Throws() =>
        Assert.ThrowsExactly<InvalidDataException>(() => Parse("Item 1 2 3", "Gabarito E C"));

    [TestMethod]
    public void Parse_RepeatedQuestion_ThrowsNamingIt()
    {
        var exception = Assert.ThrowsExactly<InvalidDataException>(
            () => Parse("Item 1 2", "Gabarito E C", "2 3", "C E"));

        Assert.AreEqual("o gabarito traz a questão 2 mais de uma vez", exception.Message);
    }

    [TestMethod]
    public void Parse_NoAnswers_Throws() =>
        Assert.ThrowsExactly<InvalidDataException>(() => Parse("CARGO 9: TÉCNICO"));

    private static IReadOnlyDictionary<int, string> Parse(params string[] lines) =>
        CebraspeAnswerKeyParser.Parse([.. lines.Select(line => new TextLine(Indent: 0, line))]);
}
