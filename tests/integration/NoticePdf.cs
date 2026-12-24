using System.Globalization;
using System.Text;

namespace Passway.Integration.Tests;

internal static class NoticePdf
{
    public const string FirstPage = """
        CÂMARA MUNICIPAL EXEMPLO - CME
        EDITAL Nº 1 - CME, DE 10 DE JANEIRO DE 2027
        1.1 O concurso será executado pela Banca Exemplo.
        7.1 As provas terão a duração de 4 horas.
        PROVA/TIPO ÁREA DE CONHECIMENTO NÚMERO DE ITENS
        (P1) Objetiva Conhecimentos Básicos 50
        (P2) Objetiva Conhecimentos Específicos 70
        """;

    public const string SecondPage = """
        15 DOS OBJETOS DE AVALIAÇÃO
        CONHECIMENTOS BÁSICOS
        LÍNGUA PORTUGUESA: 1 Crase. 2 Pontuação. 3 Coesão textual.
        ATUALIDADES (SOMENTE PARA A PROVA DISCURSIVA): 1 Temas.
        CONHECIMENTOS ESPECÍFICOS
        CARGO 1: ANALISTA
        DIREITO ADMINISTRATIVO: 1 Atos administrativos. 2 Licitações.
        CARGO 2: TÉCNICO
        ARQUIVOLOGIA: 1 Protocolo.
        """;

    public static byte[] Create(params string[] pages)
    {
        const int firstPageId = 4;
        var pageIds = pages.Select((_, index) => firstPageId + (index * 2)).ToList();
        List<string> objects =
        [
            "<< /Type /Catalog /Pages 2 0 R >>",
            $"<< /Type /Pages /Count {pages.Length} /Kids [{string.Join(' ', pageIds.Select(id => $"{id} 0 R"))}] >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>",
            .. pages.Zip(pageIds).SelectMany(page => CreatePage(page.First, page.Second)),
        ];

        var pdf = new StringBuilder("%PDF-1.4\n");
        var offsets = new List<int>();
        foreach (var (content, index) in objects.Select((content, index) => (content, index)))
        {
            offsets.Add(pdf.Length);
            pdf.Append(CultureInfo.InvariantCulture, $"{index + 1} 0 obj\n{content}\nendobj\n");
        }

        var tableOffset = pdf.Length;
        pdf.Append(CultureInfo.InvariantCulture, $"xref\n0 {objects.Count + 1}\n0000000000 65535 f \n");
        foreach (var offset in offsets)
        {
            pdf.Append(CultureInfo.InvariantCulture, $"{offset:D10} 00000 n \n");
        }

        pdf.Append(
            CultureInfo.InvariantCulture,
            $"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{tableOffset}\n%%EOF");
        return Encoding.Latin1.GetBytes(pdf.ToString());
    }

    private static string[] CreatePage(string text, int id)
    {
        var lines = text.ReplaceLineEndings("\n").Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Replace("(", @"\(", StringComparison.Ordinal).Replace(")", @"\)", StringComparison.Ordinal))
            .Select(line => $"({line}) Tj T*");
        var content = $"BT /F1 10 Tf 20 TL 40 780 Td {string.Join('\n', lines)} ET";
        return
        [
            $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 3 0 R >> >> /Contents {id + 1} 0 R >>",
            $"<< /Length {content.Length} >>\nstream\n{content}\nendstream",
        ];
    }
}
