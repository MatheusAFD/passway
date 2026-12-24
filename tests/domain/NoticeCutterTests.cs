using Passway.Domain.ExamNotices;

namespace Passway.Domain.Tests;

[TestClass]
public sealed class NoticeCutterTests
{
    private const string Notice = """
        TRIBUNAL EXEMPLO
        15 DOS OBJETOS DE AVALIAÇÃO (HABILIDADES E CONHECIMENTOS)
        15.1 Os itens avaliarão habilidades.
        CONHECIMENTOS BÁSICOS
        LÍNGUA PORTUGUESA: 1 Compreensão de textos. 1.1 Tipos textuais. 2 Crase. 3 Lei nº 8 Federal.
        12
        NOÇÕES DE INFORMÁTICA (EXCETO PARA O CARGO 2: ANALISTA – ESPECIALIDADE:
        ANÁLISE DE SISTEMAS): 1 Planilhas. 2 Correio eletrônico.
        LÍNGUA INGLESA (APENAS PARA O CARGO 2: ANALISTA – ESPECIALIDADE:
        ANÁLISE DE SISTEMAS E PARA O CARGO 3: TÉCNICO): 1 Reading.
        RACIOCÍNIO LÓGICO (APENAS PARA NÍVEL SUPERIOR): 1 Proposições.
        ATUALIDADES (SOMENTE PARA A PROVA DISCURSIVA): 1 Temas atuais.
        CONHECIMENTOS ESPECÍFICOS
        CARGO 1: ANALISTA – ESPECIALIDADE: ENFERMAGEM DO
        TRABALHO
        1 Saúde do trabalhador. 1.1 Normas. 2 Primeiros socorros.
        CARGO 2: ANALISTA – ESPECIALIDADE: ANÁLISE DE SISTEMAS
        ENGENHARIA DE SOFTWARE: 1 Testes. 2 Métodos ágeis.
        BANCO DE
        DADOS: 1 Modelo relacional.
        CARGO 3: TÉCNICO
        ARQUIVO: 1 Gestão de documentos. 2 Protocolo.
        MARIA DE EXEMPLO SILVA
        Presidente do Tribunal Exemplo da 10ª Região
        ANEXO I
        CRONOGRAMA: 1 Inscrições.
        ANEXO II
        LAUDO: 1 Assinatura.
        """;

    [TestMethod]
    public void FindPositions_ReadsNamesOnTwoLines()
    {
        var positions = NoticeCutter.FindPositions([Notice]);

        CollectionAssert.AreEqual(
            new[]
            {
                new NoticePosition(1, "Analista – Especialidade: Enfermagem do Trabalho"),
                new NoticePosition(2, "Analista – Especialidade: Análise de Sistemas"),
                new NoticePosition(3, "Técnico"),
            },
            positions.ToArray());
    }

    [TestMethod]
    public void FindPositions_WithoutContentSection_IsEmpty()
    {
        Assert.IsEmpty(NoticeCutter.FindPositions(["CARGO 1: ANALISTA\nVagas: 10"]));
    }

    [TestMethod]
    public void CutPosition_KeepsOnlyWhatIsForThatPosition()
    {
        var cut = Cut(3);

        CollectionAssert.AreEqual(
            new[] { "Língua Portuguesa", "Noções de Informática", "Língua Inglesa", "Raciocínio Lógico", "Arquivo" },
            cut.Subjects.Select(subject => subject.Name).ToArray());
        CollectionAssert.AreEqual(
            new[] { NoticePart.Common, NoticePart.Common, NoticePart.Common, NoticePart.Common, NoticePart.Specific },
            cut.Subjects.Select(subject => subject.Part).ToArray());
    }

    [TestMethod]
    public void CutPosition_ListedInAnException_DropsTheSubject()
    {
        CollectionAssert.DoesNotContain(
            Cut(2).Subjects.Select(subject => subject.Name).ToArray(),
            "Noções de Informática");
    }

    [TestMethod]
    public void CutPosition_NamesTheSubjectsItSkipped()
    {
        CollectionAssert.AreEqual(new[]
            {
                new SkippedSubject("Língua Inglesa", "1 Reading."),
                new SkippedSubject("Atualidades", "1 Temas atuais."),
            },
            Cut(1).SkippedSubjects.ToArray());
    }

    [TestMethod]
    public void CutPosition_ConditionThatCannotBeRead_IsKeptAndFlagged()
    {
        var unclear = Assert.ContainsSingle(Cut(1).Subjects.Where(subject => subject.IsConditionUnclear));

        Assert.AreEqual("Raciocínio Lógico", unclear.Name);
    }

    [TestMethod]
    public void CutPosition_GroupsSubItemsAndIgnoresPageNumbersAndLawNumbers()
    {
        CollectionAssert.AreEqual(
            new[]
            {
                new NoticeItem("1.1", "1 Compreensão de textos. 1.1 Tipos textuais."),
                new NoticeItem("1.2", "2 Crase."),
                new NoticeItem("1.3", "3 Lei nº 8 Federal."),
            },
            Cut(1).Subjects[0].Items.ToArray());
    }

    [TestMethod]
    public void CutPosition_WithoutSubjectHeading_IsNamedAfterTheSpeciality()
    {
        var subject = Cut(1).Subjects[^1];

        Assert.AreEqual("Enfermagem do Trabalho", subject.Name);
        Assert.HasCount(2, subject.Items);
    }

    [TestMethod]
    public void CutPosition_SubjectOnTwoLines_KeepsTheWholeName()
    {
        CollectionAssert.AreEqual(
            new[] { "Engenharia de Software", "Banco de Dados" },
            Cut(2).Subjects.Where(subject => subject.Part == NoticePart.Specific)
                .Select(subject => subject.Name).ToArray());
    }

    [TestMethod]
    public void CutPosition_LastPosition_StopsBeforeTheSignatureAndTheAnnex()
    {
        Assert.AreEqual("2 Protocolo.", Cut(3).Subjects[^1].Items[^1].Text);
    }

    [TestMethod]
    public void CutPosition_UnknownNumber_IsNull()
    {
        Assert.IsNull(NoticeCutter.CutPosition([Notice], 9));
    }

    [TestMethod]
    [DataRow("CONHECIMENTOS BÁSICOS PARA OS CARGOS 1 A 3", true)]
    [DataRow("CONHECIMENTOS BÁSICOS PARA OS CARGOS 1, 2 E 3", true)]
    [DataRow("CONHECIMENTOS BÁSICOS PARA OS CARGOS 4 A 6", false)]
    [DataRow("CONHECIMENTOS BÁSICOS PARA TODOS OS CARGOS", true)]
    public void CutPosition_CommonBlockForSomePositions_FollowsItsHeading(string heading, bool isIncluded)
    {
        var notice = $"""
            1 DOS OBJETOS DE AVALIAÇÃO
            {heading}
            ÉTICA: 1 Valores.
            CONHECIMENTOS ESPECÍFICOS
            CARGO 2: TÉCNICO
            ARQUIVO: 1 Protocolo.
            """;

        var cut = NoticeCutter.CutPosition([notice], 2);

        Assert.AreEqual(isIncluded, cut!.Subjects.Any(subject => subject.Name == "Ética"));
        Assert.AreEqual(!isIncluded, cut.SkippedSubjects.Any(subject => subject.Name == "Ética"));
    }

    [TestMethod]
    public void CutPages_TextWithoutNumbers_HasOneItemPerSentence()
    {
        var cut = NoticeCutter.CutPages(
            ["capa", "Gestão de pessoas; clima organizacional. Liderança.", "fim"], "Analista", 2, 2);

        var subject = Assert.ContainsSingle(cut!.Subjects);
        Assert.AreEqual("Analista", subject.Name);
        CollectionAssert.AreEqual(
            new[] { "Gestão de pessoas; clima organizacional.", "Liderança." },
            subject.Items.Select(item => item.Text).ToArray());
    }

    [TestMethod]
    public void CutPages_HeadingsWithoutNumbers_AreSubjects()
    {
        var cut = NoticeCutter.CutPages(
            ["LÍNGUA PORTUGUESA: Crase. Pontuação.\nDIREITO PENAL: Crimes."], "Analista", 1, 1);

        CollectionAssert.AreEqual(
            new[] { "Língua Portuguesa", "Direito Penal" },
            cut!.Subjects.Select(subject => subject.Name).ToArray());
    }

    [TestMethod]
    public void CutPages_TextBeforeTheFirstHeading_IsNotLost()
    {
        var cut = NoticeCutter.CutPages(
            ["Legislação do órgão.\nDIREITO PENAL: 1 Crimes. 2 Penas."], "Analista", 1, 1);

        CollectionAssert.AreEqual(
            new[] { "1.0", "1.1", "1.2" },
            cut!.Subjects[0].Items.Select(item => item.Id).ToArray());
        Assert.AreEqual("Legislação do órgão.", cut.Subjects[0].Items[0].Text);
    }

    [TestMethod]
    public void CutPosition_NumberedTextBeforeTheFirstHeading_IsASubjectOfItsOwn()
    {
        const string notice = """
            1 DOS OBJETOS DE AVALIAÇÃO
            CONHECIMENTOS ESPECÍFICOS
            CARGO 1: ANALISTA JUDICIÁRIO – ÁREA: APOIO ESPECIALIZADO DO TRIBUNAL – ESPECIALIDADE: HISTÓRIA
            ANTIGA
            1 Fontes. 2 Memória.
            GESTÃO DE TI: 1 Contratos.
            """;

        var cut = NoticeCutter.CutPosition([notice], 1);

        CollectionAssert.AreEqual(
            new[] { "História Antiga", "Gestão de TI" },
            cut!.Subjects.Select(subject => subject.Name).ToArray());
        CollectionAssert.AreEqual(
            new[] { "1.1", "1.2" },
            cut.Subjects[0].Items.Select(item => item.Id).ToArray());
    }

    [TestMethod]
    [DataRow(0, 1)]
    [DataRow(2, 1)]
    [DataRow(1, 3)]
    public void CutPages_PagesThatDoNotExist_IsNull(int first, int last)
    {
        Assert.IsNull(NoticeCutter.CutPages(["Um tema.", "Outro tema."], "Analista", first, last));
    }

    [TestMethod]
    public void CutPages_EmptyPages_IsNull()
    {
        Assert.IsNull(NoticeCutter.CutPages(["  \n 12 \n"], "Analista", 1, 1));
    }

    private static NoticeCut Cut(int number) =>
        NoticeCutter.CutPosition([Notice], number) ?? throw new AssertFailedException("The position was not cut");
}
