using Passway.Domain.Import;

namespace Passway.Domain.Tests;

[TestClass]
public sealed class ExamNoticeFileValidatorTests
{
    private static readonly IReadOnlyList<CatalogSubject> Catalog =
        [new("portugues", "Língua Portuguesa", [new("crase", "Crase")])];

    private static readonly ExamNoticeItemFile ValidItem = new("Emprego da crase", ["crase"]);

    private static readonly ExamNoticeSubjectFile ValidSubject =
        new("portugues", "Português", 1m, 10, [ValidItem]);

    [TestMethod]
    public void Validate_ValidFile_ReturnsNoErrors()
    {
        Assert.IsEmpty(Validate(ValidSubject));
    }

    [TestMethod]
    public void Validate_UnknownTopic_ReturnsError()
    {
        var errors = Validate(ValidSubject with { Items = [ValidItem with { Topics = ["craze"] }] });

        Assert.AreEqual(
            "tj-2027: assunto \"craze\" não existe no catálogo",
            Assert.ContainsSingle(errors));
    }

    [TestMethod]
    public void Validate_UnknownSubject_ReturnsError()
    {
        var errors = Validate(ValidSubject with { Subject = "latim" });

        Assert.AreEqual(
            "tj-2027: matéria \"latim\" não existe no catálogo",
            Assert.ContainsSingle(errors));
    }

    [TestMethod]
    public void Validate_ZeroWeight_ReturnsError()
    {
        var errors = Validate(ValidSubject with { Weight = 0m });

        Assert.AreEqual(
            "tj-2027: peso de \"Português\" deve ser maior que zero",
            Assert.ContainsSingle(errors));
    }

    [TestMethod]
    public void Validate_NegativeQuestionCount_ReturnsError()
    {
        var errors = Validate(ValidSubject with { QuestionCount = -1 });

        Assert.AreEqual(
            "tj-2027: número de questões de \"Português\" não pode ser negativo",
            Assert.ContainsSingle(errors));
    }

    [TestMethod]
    public void Validate_ItemWithoutTopics_ReturnsError()
    {
        var errors = Validate(ValidSubject with { Items = [ValidItem with { Topics = [] }] });

        Assert.AreEqual(
            "tj-2027: tópico \"Emprego da crase\" precisa de ao menos um assunto",
            Assert.ContainsSingle(errors));
    }

    [TestMethod]
    public void Validate_SeveralProblems_ReturnsAll()
    {
        var errors = Validate(ValidSubject with { Subject = "latim", Weight = -1m, QuestionCount = -1 });

        Assert.HasCount(3, errors);
    }

    private static IReadOnlyList<string> Validate(ExamNoticeSubjectFile subject) =>
        ExamNoticeFileValidator.Validate(
            new ExamNoticeFile("tj-2027", "TJ 2027", "TJ", "FGV", 2027, null, [subject]),
            Catalog);
}
