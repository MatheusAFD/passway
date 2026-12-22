using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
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
        var client = CreateClient(Environments.Production);
        var token = await _api.RequestTokenAsync(client, "ana@example.com", Token);
        (await client.PostAsJsonAsync("/api/auth/magic-link/verify", new { token }, Token)).EnsureSuccessStatusCode();

        var response = await client.GetAsync(url, Token);

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    private HttpClient CreateClient(string environment) =>
        _api.WithWebHostBuilder(builder => builder.UseEnvironment(environment))
            .CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
}
