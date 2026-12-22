using System.Text.Json;
using Passway.Domain.Exams;
using Passway.Importer;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace Passway.Importer.Tests;

[TestClass]
public sealed class ExtractCommandTests
{
    private const double LeftColumn = 28;
    private const double RightColumn = 303;

    private readonly string _directory = Directory.CreateTempSubdirectory("passway-").FullName;

    [TestCleanup]
    public void DeleteFiles() => Directory.Delete(_directory, recursive: true);

    [TestMethod]
    public void Run_TwoColumnExam_WritesDraftInReadingOrder()
    {
        var path = Extract();

        Assert.AreEqual("001-orgao-cb1.json", Path.GetFileName(path));
        var exam = JsonSerializer.Deserialize<ExamFile>(File.ReadAllText(path), ImporterJson.Options)!;
        Assert.AreEqual("001-orgao-cb1", exam.Slug);
        Assert.AreEqual("Cebraspe", exam.Board);
        CollectionAssert.AreEqual(
            new[]
            {
                "1 Primeira linha e continua aqui. C",
                "2 Segunda. E",
                "3 Terceira na outra coluna. C",
            },
            exam.Questions
                .Select(question => $"{question.Number} {question.Statement} {question.Answer}")
                .ToArray());
        Assert.IsTrue(exam.Questions.All(question => question.Command == "Julgue os itens."));
    }

    [TestMethod]
    public void Run_DraftAlreadyExists_KeepsIt()
    {
        var path = Extract();
        File.WriteAllText(path, "assuntos preenchidos");

        Assert.ThrowsExactly<InvalidDataException>(() => Extract());

        Assert.AreEqual("assuntos preenchidos", File.ReadAllText(path));
    }

    [TestMethod]
    public void Run_UnknownBoard_Throws()
    {
        var exception = Assert.ThrowsExactly<InvalidDataException>(() => Extract(header: "OUTRA BANCA"));

        Assert.AreEqual("ainda não sei ler provas desta banca", exception.Message);
    }

    [TestMethod]
    public void Run_MissingPdf_ThrowsNamingIt()
    {
        var missing = Path.Combine(_directory, "nao-existe.pdf");

        var exception = Assert.ThrowsExactly<InvalidDataException>(
            () => ExtractCommand.Run(missing, missing, _directory));

        Assert.AreEqual($"não achei o arquivo {missing}", exception.Message);
    }

    private string Extract(string header = "CEBRASPE - EDITAL 2027")
    {
        var examPdf = WritePdf(
            "001_ORGAO_CB1.PDF",
            (405, 803, header),
            (RightColumn, 700, "3 Terceira na outra"),
            (RightColumn + 18, 689, "coluna."),
            (LeftColumn, 698, "Julgue os itens."),
            (LeftColumn, 680, "1 Primeira linha"),
            (LeftColumn + 18, 669, "e continua aqui."),
            (LeftColumn, 650, "2 Segunda."));
        var answerKeyPdf = WritePdf("GAB.PDF", (45, 565, "Item 1 2 3"), (33, 558, "Gabarito C E C"));

        return ExtractCommand.Run(examPdf, answerKeyPdf, Path.Combine(_directory, "exams"));
    }

    private string WritePdf(string name, params (double X, double Y, string Text)[] lines)
    {
        var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.TimesRoman);
        var page = builder.AddPage(PageSize.A4);
        foreach (var (x, y, text) in lines)
        {
            page.AddText(text, fontSize: 10, new PdfPoint(x, y), font);
        }

        var path = Path.Combine(_directory, name);
        File.WriteAllBytes(path, builder.Build());
        return path;
    }
}
