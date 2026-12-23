namespace Passway.Domain.Radar;

public static class OfficialSource
{
    private static readonly string[] Domains =
    [
        "gov.br",
        "jus.br",
        "leg.br",
        "mp.br",
        "def.br",
        "mil.br",
        "edu.br",
        "cebraspe.org.br",
        "cesgranrio.org.br",
        "concursosfcc.com.br",
        "consulplan.net",
        "fgv.br",
        "ibfc.org.br",
        "idecan.org.br",
        "institutoaocp.org.br",
        "quadrix.org.br",
        "vunesp.com.br",
    ];

    public static bool IsOfficial(Uri page)
    {
        ArgumentNullException.ThrowIfNull(page);
        return Domains.Any(domain =>
            page.Host.Equals(domain, StringComparison.OrdinalIgnoreCase)
            || page.Host.EndsWith($".{domain}", StringComparison.OrdinalIgnoreCase));
    }
}
