using System.Diagnostics;
using Passway.Domain.ExamNotices;

namespace Passway.Domain.Tests;

[TestClass]
public sealed class NoticeCutterSafetyTests
{
    private const int HostileLength = 300_000;

    private static readonly TimeSpan MaxCutTime = TimeSpan.FromSeconds(3);

    [TestMethod]
    [DataRow("ATUALIDADES: Temas de política e economia.", "Atualidades")]
    [DataRow("ATUALIDADES (PARA TODOS OS CARGOS): Temas de política e economia.", "Atualidades")]
    public void SkippedSubject_DoesNotTakeTheNextOneWithIt(string next, string name)
    {
        var cut = CutCommon($"DIREITO PENAL (APENAS PARA O CARGO 2): 1 Crimes. 2 Penas.\n{next}");

        Assert.Contains(name, GetNames(cut));
        Assert.AreEqual(
            new SkippedSubject("Direito Penal", "1 Crimes. 2 Penas."), Assert.ContainsSingle(cut.SkippedSubjects));
    }

    [TestMethod]
    public void SkippedSubject_KeepsWhatCouldNotBeSplitInItsText()
    {
        var cut = CutCommon("DIREITO PENAL (APENAS PARA O CARGO 2): 1 Crimes.\nLEI Nº 8.112/1990: 1 Provimento.");

        Assert.Contains("Provimento", Assert.ContainsSingle(cut.SkippedSubjects).Text);
    }

    [TestMethod]
    public void SkippedFirstSubject_KeepsTheTextBeforeIt()
    {
        var cut = CutCommon("Legislação do órgão.\nDIREITO PENAL (APENAS PARA O CARGO 2): 1 Crimes.\nÉTICA: 1 Valores.");

        Assert.Contains("Legislação do órgão.", GetText(cut));
        Assert.DoesNotContain("Crimes", GetText(cut));
    }

    [TestMethod]
    public void SharedSpecificContent_IsForEveryPosition()
    {
        const string notice = """
            1 DOS OBJETOS DE AVALIAÇÃO
            CONHECIMENTOS BÁSICOS
            ÉTICA: 1 Valores.
            CONHECIMENTOS ESPECÍFICOS
            LEGISLAÇÃO (PARA TODOS OS CARGOS): 1 Regimento interno.
            CARGO 1: ANALISTA
            REDES: 1 TCP.
            CARGO 2: TÉCNICO
            ARQUIVO: 1 Protocolo.
            """;

        CollectionAssert.AreEqual(new[] { "Ética", "Legislação", "Redes" }, GetNames(Cut(notice, 1)));
        CollectionAssert.AreEqual(new[] { "Ética", "Legislação", "Arquivo" }, GetNames(Cut(notice, 2)));
    }

    [TestMethod]
    public void SubjectBeforeTheCommonHeading_IsKept()
    {
        const string notice = """
            1 DOS OBJETOS DE AVALIAÇÃO
            1.1 Os itens avaliarão habilidades.
            REDAÇÃO OFICIAL: 1 Manual.
            CONHECIMENTOS BÁSICOS
            ÉTICA: 1 Valores.
            CONHECIMENTOS ESPECÍFICOS
            CARGO 1: ANALISTA
            REDES: 1 TCP.
            """;

        var cut = Cut(notice, 1);

        CollectionAssert.AreEqual(new[] { "Redação Oficial", "Ética", "Redes" }, GetNames(cut));
        Assert.DoesNotContain("habilidades", GetText(cut));
    }

    [TestMethod]
    [DataRow(
        """
        CONHECIMENTOS BÁSICOS
        ÉTICA: 1 Valores.
        CONHECIMENTOS ESPECÍFICOS
        CARGO 1: ANALISTA
        REDES: 1 TCP.
        CONHECIMENTOS BÁSICOS
        CRASE: 1 Uso.
        CONHECIMENTOS ESPECÍFICOS
        CARGO 2: TÉCNICO
        ARQUIVO: 1 Protocolo.
        """,
        DisplayName = "two levels")]
    [DataRow(
        """
        CARGO 1: ANALISTA
        REDES: 1 TCP.
        CONHECIMENTOS ESPECÍFICOS
        CARGO 2: TÉCNICO
        ARQUIVO: 1 Protocolo.
        """,
        DisplayName = "position before the specific part")]
    [DataRow(
        """
        CONHECIMENTOS ESPECÍFICOS
        CARGO 1: ANALISTA
        REDES: 1 TCP.
        CONHECIMENTOS ESPECÍFICOS DE NÍVEL MÉDIO
        LEGISLAÇÃO: 1 Regimento.
        CARGO 2: TÉCNICO
        ARQUIVO: 1 Protocolo.
        """,
        DisplayName = "content shared by the next positions")]
    [DataRow(
        """
        CONHECIMENTOS ESPECÍFICOS
        CARGO 1: ANALISTA
        REDES: 1 TCP.
        CARGO 2: TÉCNICO
        ARQUIVO: 1 Protocolo.
        CARGO 1: ANALISTA
        BANCO DE DADOS: 1 SQL.
        """,
        DisplayName = "repeated position")]
    [DataRow(
        """
        CONHECIMENTOS ESPECÍFICOS
        CARGO 1: ANALISTA REDES: 1 TCP. 2 UDP.
        CARGO 2: TÉCNICO
        ARQUIVO: 1 Protocolo.
        """,
        DisplayName = "content next to the name")]
    public void LayoutThatCannotBeTrusted_AsksForThePages(string content)
    {
        var pages = new[] { $"1 DOS OBJETOS DE AVALIAÇÃO\n{content}" };

        Assert.IsEmpty(NoticeCutter.FindPositions(pages));
        Assert.IsNull(NoticeCutter.CutPosition(pages, 1));
    }

    [TestMethod]
    public void PositionsWithTheSameContent_ShareIt()
    {
        const string notice = """
            1 DOS OBJETOS DE AVALIAÇÃO
            CONHECIMENTOS ESPECÍFICOS
            CARGO 1: DELEGADO
            CARGO 2: ESCRIVÃO
            DIREITO PENAL: 1 Crimes.
            """;

        CollectionAssert.AreEqual(new[] { "Direito Penal" }, GetNames(Cut(notice, 1)));
        CollectionAssert.AreEqual(new[] { "Direito Penal" }, GetNames(Cut(notice, 2)));
    }

    [TestMethod]
    public void PositionWithoutContent_IsNotListed()
    {
        const string notice = """
            1 DOS OBJETOS DE AVALIAÇÃO
            CONHECIMENTOS BÁSICOS
            ÉTICA: 1 Valores.
            CONHECIMENTOS ESPECÍFICOS
            CARGO 1: DELEGADO
            DIREITO PENAL: 1 Crimes.
            CARGO 2: ESCRIVÃO
            """;

        Assert.AreEqual(1, Assert.ContainsSingle(NoticeCutter.FindPositions([notice])).Number);
        Assert.IsNull(NoticeCutter.CutPosition([notice], 2));
    }

    [TestMethod]
    [DataRow("SEGURANÇA DO TRABALHO: 1 NR 15 e seu\nANEXO 13. 2 NR 10. 3 NR 35.\nREDES: 1 TCP.", "TCP", DisplayName = "annex")]
    [DataRow(
        "NOÇÕES DE DIREITO CONSTITUCIONAL E\nADMINISTRATIVO: 1 Presidente da República. 2 Ministros de Estado.",
        "Ministros",
        DisplayName = "signature")]
    public void ContentThatLooksLikeTheEndOfTheNotice_IsKept(string content, string kept)
    {
        Assert.Contains(kept, GetText(Cut($"1 DOS OBJETOS DE AVALIAÇÃO\nCARGO 1: ANALISTA\n{content}", 1)));
    }

    [TestMethod]
    [DataRow("CONHECIMENTOS ESPECÍFICOS\n1 SQL. 2 HTML. 3 CSS.\n4 Redes.")]
    [DataRow("CONHECIMENTOS ESPECÍFICOS PARA O CARGO 1\n1 SQL. 2 HTML. 3 CSS.\n4 Redes.")]
    public void PartHeading_DoesNotTakeTheItemsBelowIt(string page)
    {
        var cut = NoticeCutter.CutPages([page], "Analista", 1, 1);

        CollectionAssert.AreEqual(
            new[] { "1 SQL.", "2 HTML.", "3 CSS.", "4 Redes." },
            Assert.ContainsSingle(cut!.Subjects).Items.Select(item => item.Text).ToArray());
    }

    [TestMethod]
    public void SectionTitleOnEveryPage_KeepsTheFirstPages()
    {
        string[] pages =
        [
            "ANEXO II - CONTEÚDO PROGRAMÁTICO\nCONHECIMENTOS BÁSICOS\nLÍNGUA PORTUGUESA: 1 Crase.",
            "ANEXO II - CONTEÚDO PROGRAMÁTICO\nCONHECIMENTOS ESPECÍFICOS\nCARGO 1: ANALISTA\nREDES: 1 TCP. 2 UDP.",
            "ANEXO II - CONTEÚDO PROGRAMÁTICO\nBANCO DE DADOS: 1 SQL.",
        ];

        CollectionAssert.AreEqual(
            new[] { "Língua Portuguesa", "Redes", "Banco de Dados" },
            GetNames(NoticeCutter.CutPosition(pages, 1)!));
    }

    [TestMethod]
    [DataRow("APENAS PARA OS CARGOS 1 A 10, EXCETO PARA O CARGO 5", 3)]
    [DataRow("APENAS PARA OS CARGOS 1; 2; 9", 9)]
    public void ConditionReadOnlyInPart_IsKeptAndFlagged(string condition, int number)
    {
        var cut = CutCommon($"ÉTICA ({condition}): 1 Valores.", number);

        Assert.IsTrue(cut.Subjects.Single(subject => subject.Name == "Ética").IsConditionUnclear);
    }

    [TestMethod]
    [DataRow("APENAS PARA OS CARGOS 1, 2, E 9", 9)]
    [DataRow("APENAS PARA OS CARGOS 1 AO 5", 3)]
    [DataRow("APENAS PARA AS PROVAS OBJETIVA E DISCURSIVA", 1)]
    public void ConditionThatIncludesThePosition_KeepsTheSubject(string condition, int number)
    {
        Assert.Contains("Ética", GetNames(CutCommon($"ÉTICA ({condition}): 1 Valores.", number)));
    }

    [TestMethod]
    public void CommonHeadingOnTwoLines_IsReadWhole()
    {
        var notice = """
            1 DOS OBJETOS DE AVALIAÇÃO
            CONHECIMENTOS BÁSICOS PARA OS CARGOS 1 A 10, 12 E
            13 A 20
            ÉTICA: 1 Valores.
            CONHECIMENTOS ESPECÍFICOS
            CARGO 15: ANALISTA
            REDES: 1 TCP.
            """;

        CollectionAssert.AreEqual(new[] { "Ética", "Redes" }, GetNames(Cut(notice, 15)));
    }

    [TestMethod]
    public void DigitsOfAnotherAlphabet_AreNotNumbers()
    {
        string[] pages = ["1 DOS OBJETOS DE AVALIAÇÃO\nCARGO ١: ANALISTA\nCARGO 1: TÉCNICO\nREDES (CARGOS ١ A ٢): 1 TCP."];

        Assert.AreEqual(1, Assert.ContainsSingle(NoticeCutter.FindPositions(pages)).Number);
    }

    [TestMethod]
    [DynamicData(nameof(GetHostileTexts))]
    public void HostileText_IsCutQuickly(string text)
    {
        string[] pages = [$"1 DOS OBJETOS DE AVALIAÇÃO\nCARGO 1: ANALISTA\n{text}"];
        var watch = Stopwatch.StartNew();

        NoticeCutter.FindPositions(pages);
        NoticeCutter.CutPosition(pages, 1);
        NoticeCutter.CutPages(pages, "Analista", 1, 1);
        NoticeRuleText.Find(pages);

        Assert.IsLessThan(MaxCutTime, watch.Elapsed);
    }

    private static IEnumerable<TestDataRow<string>> GetHostileTexts() =>
    [
        new($"ABCDEFGHIJKL\n{Repeat("Chefe ")}\na\nb\nc\nd") { DisplayName = "signature" },
        new($"ABC{Repeat(" ")}x") { DisplayName = "spaces" },
        new(Repeat("ABCD (x\n")) { DisplayName = "open conditions" },
        new(Repeat("DE\n")) { DisplayName = "name that never ends" },
        new(Repeat("\n")) { DisplayName = "empty lines" },
        new(Repeat("ABCD\n\n")) { DisplayName = "headings without colon" },
        new(Repeat("CARGO 1: DE\n")) { DisplayName = "positions" },
        new(Repeat("CONTEÚDO PROGRAMÁTICO\nABC: 1 X\n")) { DisplayName = "section titles" },
        new(Repeat("CONHECIMENTOS ESPECÍFICOS (\n")) { DisplayName = "part headings" },
        new(Repeat("ABC (APENAS PARA O CARGO 2): 1 X\nABC: x\n")) { DisplayName = "skipped subjects" },
    ];

    private static string Repeat(string text) => string.Concat(Enumerable.Repeat(text, HostileLength / text.Length));

    private static NoticeCut CutCommon(string content, int number = 1) => Cut(
        $"""
        1 DOS OBJETOS DE AVALIAÇÃO
        CONHECIMENTOS BÁSICOS
        {content}
        CONHECIMENTOS ESPECÍFICOS
        CARGO {number}: ANALISTA
        REDES: 1 TCP.
        """,
        number);

    private static NoticeCut Cut(string notice, int number) =>
        NoticeCutter.CutPosition([notice], number) ?? throw new AssertFailedException("The position was not cut");

    private static string[] GetNames(NoticeCut cut) => [.. cut.Subjects.Select(subject => subject.Name)];

    private static string GetText(NoticeCut cut) =>
        string.Join('\n', cut.Subjects.SelectMany(subject => subject.Items).Select(item => item.Text));
}
