using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class ApiReferenceTests(TestContext testContext)
{
    private ApiFactory _api = null!;

    private CancellationToken Token => testContext.CancellationToken;

    [TestInitialize]
    public async Task StartAsync() => _api = await ApiFactory.CreateAsync(Token);

    [TestCleanup]
    public async Task StopAsync() => await _api.DisposeAsync();

    [TestMethod]
    [DataRow("/openapi/v1.json")]
    [DataRow("/scalar")]
    public async Task Get_InDevelopmentWithoutLogin_Returns200(string url)
    {
        var response = await CreateClient(Environments.Development).GetAsync(url, Token);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [TestMethod]
    [DataRow("/openapi/v1.json")]
    [DataRow("/scalar")]
    public async Task Get_InProduction_Returns404(string url)
    {
        var response = await CreateClient(Environments.Production).GetAsync(url, Token);

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    private HttpClient CreateClient(string environment) =>
        _api.WithWebHostBuilder(builder => builder.UseEnvironment(environment)).CreateClient();
}
