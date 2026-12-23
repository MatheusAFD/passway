using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class StartupTests(TestContext testContext)
{
    private static readonly Dictionary<string, string> ProductionSettings = new()
    {
        ["ConnectionStrings:Default"] = "Host=localhost;Database=never-opened",
        ["AllowedOrigins:0"] = "https://passway.example.com",
        ["Auth:WebBaseUrl"] = "https://passway.example.com",
        ["Email:From"] = "Passway <passway@example.com>",
        ["Email:ResendApiKey"] = "test-key",
        ["Tutor:AnthropicApiKey"] = "test-key",
    };

    [TestMethod]
    public async Task Start_WithEverySetting_Answers()
    {
        await using var factory = new WebApplicationFactory<Program>();
        await using var api = Configure(factory, ProductionSettings);

        var response = await api.CreateClient().GetAsync("/health", testContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [TestMethod]
    [DataRow("ConnectionStrings:Default", "")]
    [DataRow("AllowedOrigins:0", "")]
    [DataRow("Auth:WebBaseUrl", "")]
    [DataRow("Auth:WebBaseUrl", "passway.example.com")]
    [DataRow("Auth:RequestsPerMinute", "0")]
    [DataRow("Email:From", "")]
    [DataRow("Email:ResendApiKey", "")]
    [DataRow("Tutor:AnthropicApiKey", "")]
    [DataRow("Tutor:Provider", "Subscription")]
    [DataRow("Tutor:Model", "")]
    [DataRow("Tutor:TurnsPerMinute", "0")]
    [DataRow("Tutor:TurnsPerDay", "0")]
    public async Task Start_WithAnInvalidSetting_FailsNamingIt(string setting, string value)
    {
        await using var factory = new WebApplicationFactory<Program>();
        await using var api = Configure(factory, new(ProductionSettings) { [setting] = value });

        var exception = Assert.Throws<Exception>(() => api.CreateClient());

        Assert.Contains(setting, exception.Message);
    }

    [TestMethod]
    public async Task Start_WithoutAnySetting_NamesAllOfThem()
    {
        await using var factory = new WebApplicationFactory<Program>();
        await using var api = Configure(factory, []);

        var exception = Assert.Throws<Exception>(() => api.CreateClient());

        foreach (var setting in ProductionSettings.Keys)
        {
            Assert.Contains(setting, exception.Message);
        }
    }

    private static WebApplicationFactory<Program> Configure(
        WebApplicationFactory<Program> factory,
        Dictionary<string, string> settings) =>
        factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(Environments.Production);
            foreach (var (setting, value) in settings)
            {
                builder.UseSetting(setting, value);
            }
        });
}
