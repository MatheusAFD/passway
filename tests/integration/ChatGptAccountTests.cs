using Microsoft.Extensions.DependencyInjection;
using Passway.Api.AiAccounts;
using Passway.Data.Entities;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class ChatGptAccountTests(TestContext testContext)
{
    private const string PlanAccount =
        """{"account":{"type":"chatgpt","email":"ana@example.com","planType":"plus"},"requiresOpenaiAuth":true}""";

    private CancellationToken Token => testContext.CancellationToken;

    [TestMethod]
    [DataRow(PlanAccount, AiAccountStatus.Connected)]
    [DataRow("""{"account":null,"requiresOpenaiAuth":true}""", AiAccountStatus.SignedOut)]
    [DataRow("""{"account":{"type":"apiKey"},"requiresOpenaiAuth":true}""", AiAccountStatus.NotSubscription)]
    [DataRow(
        """{"account":{"type":"amazonBedrock","usesCodexManagedCredentials":false},"requiresOpenaiAuth":false}""",
        AiAccountStatus.NotSubscription)]
    public async Task GetStatus_DependsOnTheKindOfAccount(string account, AiAccountStatus expected)
    {
        var codex = new ScriptedCodex { Results = { ["account/read"] = account } };

        Assert.AreEqual(expected, await GetStatusAsync(codex));
        Assert.IsTrue(codex.IsDisposed);
    }

    [TestMethod]
    public async Task GetStatus_NeverStartsAConversation()
    {
        var codex = new ScriptedCodex();

        await GetStatusAsync(codex);

        CollectionAssert.AreEqual(new[] { "initialize", "initialized", "account/read" }, codex.SentMethods);
    }

    [TestMethod]
    public async Task GetStatus_ProgramIsMissing_IsNotInstalled()
    {
        var codex = new ScriptedCodex { IsInstalled = false };

        Assert.AreEqual(AiAccountStatus.NotInstalled, await GetStatusAsync(codex));
    }

    [TestMethod]
    [DataRow("initialize")]
    [DataRow("account/read")]
    public async Task GetStatus_ProgramRefusesOrStops_AsksToSignInAgain(string method)
    {
        var refusing = new ScriptedCodex { RefusedMethod = method };
        var stopping = new ScriptedCodex { StopsAtMethod = method };

        Assert.AreEqual(AiAccountStatus.SignedOut, await GetStatusAsync(refusing));
        Assert.AreEqual(AiAccountStatus.SignedOut, await GetStatusAsync(stopping));
        Assert.IsTrue(refusing.IsDisposed);
        Assert.IsTrue(stopping.IsDisposed);
    }

    [TestMethod]
    public async Task GetStatus_Cancelled_StopsTheProgram()
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(Token);
        var codex = new ScriptedCodex { SilentMethod = "account/read", OnSilence = cancellation.Cancel };

        await Assert.ThrowsAsync<OperationCanceledException>(() => GetStatusAsync(codex, cancellation.Token));

        Assert.IsTrue(codex.IsDisposed);
    }

    private async Task<AiAccountStatus> GetStatusAsync(
        ScriptedCodex codex,
        CancellationToken? cancellationToken = null)
    {
        await using var api = codex.CreateApi();
        var account = api.Services.GetRequiredKeyedService<IAiAccount>(AiProvider.ChatGpt);
        return await account.GetStatusAsync(cancellationToken ?? Token);
    }
}
