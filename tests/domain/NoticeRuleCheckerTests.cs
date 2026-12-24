using Passway.Domain.ExamNotices;

namespace Passway.Domain.Tests;

[TestClass]
public sealed class NoticeRuleCheckerTests
{
    private const string Page = """
        SUPERIOR TRIBUNAL DE EXEMPLO (STE)
        EDITAL Nº 1, DE 27 DE FEVEREIRO DE 2025
        O concurso será executado pelo Centro de Provas (Ceprova).
        (P1) Conhecimentos básicos 50
        (P2) Conhecimentos específicos 70
        As provas terão a duração de 3 horas e 30 minutos e serão aplicadas em 1º/6/2025 ou em 8 de junho de 2025.
        1,00 ponto negativo, caso a resposta esteja em discordância com o gabarito.
        Será reprovado quem obtiver nota inferior a 40,50 pontos no conjunto das provas.
        """;

    [TestMethod]
    [DataRow("3 horas e 30 minutos", 210)]
    [DataRow("duração de 3 horas  e\n30 minutos", 210)]
    public void Check_DurationInItsExcerpt_IsAccepted(string excerpt, int minutes)
    {
        Assert.AreEqual(minutes, Check(NoticeRuleField.DurationMinutes, $"{minutes}", excerpt).DurationMinutes);
    }

    [TestMethod]
    [DataRow("2025-06-01", "aplicadas em 1º/6/2025")]
    [DataRow("2025-06-08", "8 de junho de 2025")]
    public void Check_DateInItsExcerpt_IsAccepted(string date, string excerpt)
    {
        Assert.AreEqual(
            DateOnly.ParseExact(date, "yyyy-MM-dd", provider: null),
            Check(NoticeRuleField.ExamDate, date, excerpt).ExamDate);
    }

    [TestMethod]
    public void Check_NumbersInTheirExcerpts_AreAccepted()
    {
        Assert.AreEqual(1m, Check(NoticeRuleField.WrongAnswerPenalty, "1", "1,00 ponto negativo").WrongAnswerPenalty);
        Assert.AreEqual(40.5m, Check(NoticeRuleField.MinimumScore, "40.5", "inferior a 40,50 pontos").MinimumScore);
        Assert.AreEqual(2025, Check(NoticeRuleField.Year, "2025", "27 DE FEVEREIRO DE 2025").Year);
        Assert.AreEqual(
            50, Check(NoticeRuleField.CommonQuestionCount, "50", "Conhecimentos básicos 50").CommonQuestionCount);
        Assert.AreEqual(
            70,
            Check(NoticeRuleField.SpecificQuestionCount, "70", "Conhecimentos específicos 70").SpecificQuestionCount);
    }

    [TestMethod]
    public void Check_TextsInTheirExcerpts_AreAccepted()
    {
        Assert.AreEqual("STE", Check(NoticeRuleField.Acronym, "STE", "TRIBUNAL DE EXEMPLO (STE)").Acronym);
        Assert.AreEqual(
            "Superior Tribunal de Exemplo",
            Check(NoticeRuleField.Organization, "Superior Tribunal de Exemplo", "SUPERIOR TRIBUNAL DE EXEMPLO")
                .Organization);
        Assert.AreEqual("Ceprova", Check(NoticeRuleField.Board, "Ceprova", "Centro de Provas (Ceprova)").Board);
    }

    [TestMethod]
    [DataRow(NoticeRuleField.DurationMinutes, "240", "3 horas e 30 minutos")]
    [DataRow(NoticeRuleField.DurationMinutes, "240", "duração de 4 horas")]
    [DataRow(NoticeRuleField.ExamDate, "2025-06-02", "1º/6/2025")]
    [DataRow(NoticeRuleField.ExamDate, "2025-06-01", "duração de 3 horas")]
    [DataRow(NoticeRuleField.MinimumScore, "40", "inferior a 40,50 pontos")]
    [DataRow(NoticeRuleField.CommonQuestionCount, "5", "Conhecimentos básicos 50")]
    [DataRow(NoticeRuleField.Board, "Cebraspe", "Centro de Provas (Ceprova)")]
    [DataRow(NoticeRuleField.Year, "0", "")]
    [DataRow(NoticeRuleField.Year, "abc", "2025")]
    public void Check_ValueOutsideTheExcerptOrExcerptOutsideTheNotice_StaysBlank(
        NoticeRuleField field, string value, string excerpt)
    {
        Assert.AreEqual(NoticeRules.Empty, Check(field, value, excerpt));
    }

    [TestMethod]
    public void Find_KeepsTheRulesAndDropsTheRest()
    {
        var filler = string.Join('\n', Enumerable.Repeat("Texto sem importância.", 60));

        var text = NoticeRuleText.Find([Page, filler, "As provas terão a duração de 5 horas.", filler]);

        Assert.Contains("SUPERIOR TRIBUNAL DE EXEMPLO", text);
        Assert.Contains("duração de 5 horas", text);
        Assert.IsLessThan(filler.Length, text.Length - Page.Length);
        Assert.IsLessThanOrEqualTo(NoticeRuleText.MaxLength, text.Length);
    }

    [TestMethod]
    [DataRow(70, 3, new[] { 24, 23, 23 })]
    [DataRow(50, 5, new[] { 10, 10, 10, 10, 10 })]
    [DataRow(2, 3, new[] { 1, 1, 0 })]
    public void EvenSplit_SharesTheRemainderFromTheStart(int total, int count, int[] expected)
    {
        CollectionAssert.AreEqual(expected, EvenSplit.Of(total, count).ToArray());
    }

    private static NoticeRules Check(NoticeRuleField field, string value, string excerpt) =>
        NoticeRuleChecker.Check([Page], [new NoticeFact(field, value, excerpt)]);
}
