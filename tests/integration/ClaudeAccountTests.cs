using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Passway.Api.AiAccounts;
using Passway.Data.Entities;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class ClaudeAccountTests(TestContext testContext)
{
    private const string Connected = """
        {"loggedIn":true,"authMethod":"claude.ai","apiProvider":"firstParty","email":"ana@example.com"}
        """;

    [TestMethod]
    [DataRow(Connected, AiAccountStatus.Connected)]
    [DataRow("""{"loggedIn":false,"authMethod":"none","apiProvider":"firstParty"}""", AiAccountStatus.SignedOut)]
    [DataRow("""{"loggedIn":true,"authMethod":"api_key","apiProvider":"firstParty"}""", AiAccountStatus.NotSubscription)]
    [DataRow("""{"loggedIn":true,"authMethod":"oauth_token","apiProvider":"firstParty"}""", AiAccountStatus.NotSubscription)]
    [DataRow("""{"loggedIn":true,"authMethod":"claude.ai","apiProvider":"bedrock"}""", AiAccountStatus.NotSubscription)]
    [DataRow("""{"loggedIn":true}""", AiAccountStatus.NotSubscription)]
    [DataRow("Something went wrong", AiAccountStatus.SignedOut)]
    [DataRow("null", AiAccountStatus.SignedOut)]
    [DataRow("[]", AiAccountStatus.SignedOut)]
    [DataRow("", AiAccountStatus.SignedOut)]
    public async Task GetStatus_ReadsWhatTheProgramPrints(string output, AiAccountStatus expected)
    {
        Assert.AreEqual(expected, await GetStatusAsync(new FakeCommandRunner(output)));
    }

    [TestMethod]
    public async Task GetStatus_OutputInManyLines_IsReadAsOne()
    {
        var commands = new FakeCommandRunner(
            "{",
            "  \"loggedIn\": true,",
            "  \"authMethod\": \"claude.ai\",",
            "  \"apiProvider\": \"firstParty\"",
            "}");

        Assert.AreEqual(AiAccountStatus.Connected, await GetStatusAsync(commands));
    }

    [TestMethod]
    public async Task GetStatus_ProgramIsMissing_IsNotInstalled()
    {
        var commands = new FakeCommandRunner { IsInstalled = false };

        Assert.AreEqual(AiAccountStatus.NotInstalled, await GetStatusAsync(commands));
    }

    [TestMethod]
    public async Task GetStatus_ProgramCannotRun_AsksToSignInAgain()
    {
        await using var factory = new WebApplicationFactory<Program>();
        await using var api = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(Environments.Development);
            builder.UseSetting("Tutor:Provider", "Subscription");
            builder.UseSetting("Tutor:Programs:claude", "/etc/hosts");
        });
        var account = api.Services.GetRequiredKeyedService<IAiAccount>(AiProvider.Claude);

        Assert.AreEqual(AiAccountStatus.SignedOut, await account.GetStatusAsync(testContext.CancellationToken));
    }

    [TestMethod]
    public async Task GetStatus_AsksOnlyForTheStatusAndCleansUp()
    {
        var commands = new FakeCommandRunner(Connected);

        await GetStatusAsync(commands);

        var started = Assert.ContainsSingle(commands.Started);
        Assert.AreEqual("claude", started.Command.Program);
        CollectionAssert.AreEqual(new[] { "auth", "status" }, started.Command.Arguments.ToArray());
        Assert.IsTrue(started.IsInputClosed);
        Assert.IsTrue(started.IsDisposed);
    }

    private async Task<AiAccountStatus> GetStatusAsync(FakeCommandRunner commands)
    {
        await using var factory = new WebApplicationFactory<Program>();
        await using var api = commands.CreateApi(factory);
        var account = api.Services.GetRequiredKeyedService<IAiAccount>(AiProvider.Claude);
        return await account.GetStatusAsync(testContext.CancellationToken);
    }
}
