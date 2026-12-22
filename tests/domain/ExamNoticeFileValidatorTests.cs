using Passway.Domain.Import;

namespace Passway.Domain.Tests;

[TestClass]
public sealed class ExamNoticeFileValidatorTests
{
    private static readonly IReadOnlyList<CatalogSubject> Catalog =
        [new("portugues", "Língua Portuguesa", [new("crase", "Crase")])];

    private static readonly ExamNoticeItemFile ValidItem = new("Emprego da crase", ["crase"]);

    private static readonly ExamNoticeSubjectFile ValidSubject =
        new("portugues", "Português", Weight: 1m, QuestionCount: 10, [ValidItem]);

    private static readonly ExamPartFile ValidPart = new("Básicos", "prova", PointsPerQuestion: 1m, MinimumScore: 10m);

    private static readonly ExamRulesFile ValidRules = new(
        DurationMinutes: 210,
        OfficialDurationMinutes: 270,
        WrongAnswerPenalty: 1m,
        MinimumScore: 40m,
        [ValidPart]);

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

    [TestMethod]
    public void Validate_NoQuestionsInAnySubject_ReturnsError()
    {
        var errors = Validate(ValidSubject with { QuestionCount = 0 });

        Assert.AreEqual("tj-2027: a prova não tem questões", Assert.ContainsSingle(errors));
    }

    [TestMethod]
    public void Validate_ExamWithoutParts_ReturnsNoErrors()
    {
        Assert.IsEmpty(Validate(ValidSubject, ValidRules with { Parts = [] }));
    }

    [TestMethod]
    public void Validate_ZeroDuration_ReturnsError()
    {
        var errors = Validate(ValidSubject, ValidRules with { DurationMinutes = 0 });

        Assert.AreEqual("tj-2027: duração da prova deve ser maior que zero", Assert.ContainsSingle(errors));
    }

    [TestMethod]
    public void Validate_NegativePenalty_ReturnsError()
    {
        var errors = Validate(ValidSubject, ValidRules with { WrongAnswerPenalty = -1m });

        Assert.AreEqual("tj-2027: desconto por erro não pode ser negativo", Assert.ContainsSingle(errors));
    }

    [TestMethod]
    public void Validate_PartWithoutPoints_ReturnsError()
    {
        var errors = Validate(ValidSubject, ValidRules with { Parts = [ValidPart with { PointsPerQuestion = 0m }] });

        Assert.AreEqual(
            "tj-2027: pontos por questão de \"Básicos\" devem ser maiores que zero",
            Assert.ContainsSingle(errors));
    }

    [TestMethod]
    public void Validate_UnknownExam_ReturnsError()
    {
        var errors = Validate(ValidSubject, ValidRules with { Parts = [ValidPart with { Exam = "outra" }] });

        Assert.AreEqual("tj-2027: prova \"outra\" não existe", Assert.ContainsSingle(errors));
    }

    [TestMethod]
    public void Validate_SameExamInTwoParts_ReturnsError()
    {
        var errors = Validate(ValidSubject, ValidRules with { Parts = [ValidPart, ValidPart] });

        Assert.AreEqual("tj-2027: prova \"prova\" aparece em mais de uma parte", Assert.ContainsSingle(errors));
    }

    private static IReadOnlyList<string> Validate(ExamNoticeSubjectFile subject, ExamRulesFile? rules = null) =>
        ExamNoticeFileValidator.Validate(
            new ExamNoticeFile("tj-2027", "TJ 2027", "TJ", "FGV", 2027, ExamDate: null, rules ?? ValidRules, [subject]),
            Catalog,
            new HashSet<string> { "prova" });
}
