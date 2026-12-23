using Passway.Domain.Radar;

namespace Passway.Domain.Tests;

[TestClass]
public sealed class OfficialSourceTests
{
    [TestMethod]
    [DataRow("https://gov.br/concursos")]
    [DataRow("https://www.exemplo.sp.gov.br/edital")]
    [DataRow("https://www.exemplo.jus.br/concurso")]
    [DataRow("https://exemplo.leg.br")]
    [DataRow("https://exemplo.mp.br")]
    [DataRow("https://exemplo.def.br")]
    [DataRow("https://exemplo.mil.br")]
    [DataRow("https://exemplo.edu.br")]
    [DataRow("http://WWW.EXEMPLO.GOV.BR/edital")]
    public void IsOfficial_GovernmentDomain_ReturnsTrue(string url)
    {
        Assert.IsTrue(OfficialSource.IsOfficial(new Uri(url)));
    }

    [TestMethod]
    [DataRow("https://cebraspe.org.br/concursos")]
    [DataRow("https://www.cebraspe.org.br/concursos")]
    [DataRow("https://conhecimento.fgv.br/concursos")]
    [DataRow("https://www.concursosfcc.com.br")]
    [DataRow("https://www.vunesp.com.br")]
    [DataRow("https://www.cesgranrio.org.br")]
    [DataRow("https://www.consulplan.net")]
    [DataRow("https://concursos.ibfc.org.br")]
    [DataRow("https://idecan.org.br")]
    [DataRow("https://www.institutoaocp.org.br")]
    [DataRow("https://site.quadrix.org.br")]
    public void IsOfficial_ExamBoard_ReturnsTrue(string url)
    {
        Assert.IsTrue(OfficialSource.IsOfficial(new Uri(url)));
    }

    [TestMethod]
    [DataRow("https://gov.br.example.com/edital")]
    [DataRow("https://naogov.br/edital")]
    [DataRow("https://notcebraspe.org.br")]
    [DataRow("https://cebraspe.org.br.example.com")]
    [DataRow("https://example.com/www.gov.br")]
    [DataRow("https://example.com/?site=gov.br")]
    [DataRow("https://www.gov.br@example.com/edital")]
    [DataRow("https://example.com.br")]
    public void IsOfficial_AnyOtherSite_ReturnsFalse(string url)
    {
        Assert.IsFalse(OfficialSource.IsOfficial(new Uri(url)));
    }

    [TestMethod]
    public void IsOfficial_NoPage_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => OfficialSource.IsOfficial(null!));
    }
}
