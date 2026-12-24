using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class AuthTests(TestContext testContext)
{
    private const string Email = "ana@example.com";

    private ApiFactory _api = null!;
    private HttpClient _client = null!;

    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestInitialize]
    public async Task StartAsync()
    {
        _api = await ApiFactory.CreateAsync(CancellationToken);
        _client = _api.CreateBrowser();
    }

    [TestCleanup]
    public async Task StopAsync() => await _api.DisposeAsync();

    [TestMethod]
    public async Task Me_WithoutCookie_Returns401()
    {
        var response = await _client.GetAsync("/api/auth/me", CancellationToken);

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    public async Task Verify_NewEmail_CreatesAccountAndSignsIn()
    {
        var token = await _api.RequestTokenAsync(_client, Email, CancellationToken);

        var response = await VerifyAsync(_client, token);

        Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode);
        var me = await _client.GetFromJsonAsync<Dictionary<string, string>>("/api/auth/me", CancellationToken);
        Assert.AreEqual(Email, me!["email"]);
        await using var db = _api.CreateContext();
        Assert.AreEqual(Email, (await db.Users.SingleAsync(CancellationToken)).Email);
    }

    [TestMethod]
    public async Task Verify_ExistingEmail_ReusesAccount()
    {
        await _api.CreateSignedInClientAsync("ana@example.com", CancellationToken);

        await _api.CreateSignedInClientAsync("ANA@Example.com", CancellationToken);

        await using var db = _api.CreateContext();
        Assert.AreEqual(1, await db.Users.CountAsync(CancellationToken));
    }

    [TestMethod]
    public async Task Verify_SetsHardenedCookie()
    {
        var token = await _api.RequestTokenAsync(_client, Email, CancellationToken);

        var response = await VerifyAsync(_client, token);

        var cookie = Assert.ContainsSingle(response.Headers.GetValues("Set-Cookie"));
        var attributes = cookie.Split("; ").Skip(1).ToArray();
        Assert.StartsWith("__Host-passway=", cookie);
        Assert.Contains("httponly", attributes);
        Assert.Contains("secure", attributes);
        Assert.Contains("samesite=lax", attributes);
        Assert.Contains("path=/", attributes);
        Assert.DoesNotContain("domain=", cookie);
    }

    [TestMethod]
    public async Task Verify_SameTokenTwice_Returns400()
    {
        var token = await _api.RequestTokenAsync(_client, Email, CancellationToken);
        await VerifyAsync(_client, token);

        var response = await VerifyAsync(_api.CreateBrowser(), token);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.IsFalse(response.Headers.Contains("Set-Cookie"));
    }

    [TestMethod]
    public async Task Verify_SameTokenTwiceAtOnce_SignsInOnce()
    {
        var token = await _api.RequestTokenAsync(_client, Email, CancellationToken);

        var responses = await Task.WhenAll(
            VerifyAsync(_api.CreateBrowser(), token),
            VerifyAsync(_api.CreateBrowser(), token));

        CollectionAssert.AreEquivalent(
            new[] { HttpStatusCode.NoContent, HttpStatusCode.BadRequest },
            responses.Select(response => response.StatusCode).ToArray());
    }

    [TestMethod]
    public async Task Verify_TwoLinksAtOnce_SignsInOnce()
    {
        for (var round = 0; round < 20; round++)
        {
            var older = await _api.RequestTokenAsync(_client, Email, CancellationToken);
            var newer = await _api.RequestTokenAsync(_client, Email, CancellationToken);

            var responses = await Task.WhenAll(
                VerifyAsync(_api.CreateBrowser(), older),
                VerifyAsync(_api.CreateBrowser(), newer));

            CollectionAssert.AreEquivalent(
                new[] { HttpStatusCode.NoContent, HttpStatusCode.BadRequest },
                responses.Select(response => response.StatusCode).ToArray());
        }
    }

    [TestMethod]
    public async Task Verify_OlderLinkAfterSignIn_Returns400()
    {
        var older = await _api.RequestTokenAsync(_client, Email, CancellationToken);
        var newer = await _api.RequestTokenAsync(_client, Email, CancellationToken);
        await VerifyAsync(_client, newer);

        var response = await VerifyAsync(_api.CreateBrowser(), older);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    [DataRow(14, HttpStatusCode.NoContent)]
    [DataRow(15, HttpStatusCode.BadRequest)]
    public async Task Verify_AfterSomeMinutes_RespectsExpiration(int minutes, HttpStatusCode expected)
    {
        var token = await _api.RequestTokenAsync(_client, Email, CancellationToken);
        _api.Clock.Now += TimeSpan.FromMinutes(minutes);

        var response = await VerifyAsync(_client, token);

        Assert.AreEqual(expected, response.StatusCode);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("nao-existe")]
    public async Task Verify_UnknownToken_Returns400(string token)
    {
        var response = await VerifyAsync(_client, token);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task RequestLink_StoresOnlyTheHash()
    {
        var token = await _api.RequestTokenAsync(_client, Email, CancellationToken);

        await using var db = _api.CreateContext();
        var link = await db.LoginLinks.SingleAsync(CancellationToken);
        CollectionAssert.AreEqual(SHA256.HashData(Encoding.UTF8.GetBytes(token)), link.TokenHash);
    }

    [TestMethod]
    public async Task RequestLink_KnownAndUnknownEmail_SameResponse()
    {
        await _api.CreateSignedInClientAsync(Email, CancellationToken);

        var known = await RequestAsync(_client, Email);
        var unknown = await RequestAsync(_client, "bia@example.com");

        Assert.AreEqual(HttpStatusCode.Accepted, known.StatusCode);
        Assert.AreEqual(HttpStatusCode.Accepted, unknown.StatusCode);
        Assert.AreEqual(
            await known.Content.ReadAsStringAsync(CancellationToken),
            await unknown.Content.ReadAsStringAsync(CancellationToken));
    }

    [TestMethod]
    public async Task RequestLink_FourthInFifteenMinutes_SendsNothing()
    {
        for (var request = 0; request < 4; request++)
        {
            var response = await RequestAsync(_client, Email);
            Assert.AreEqual(HttpStatusCode.Accepted, response.StatusCode);
        }

        Assert.HasCount(3, _api.Emails.Sent);

        _api.Clock.Now += TimeSpan.FromMinutes(15);
        await RequestAsync(_client, Email);

        Assert.HasCount(4, _api.Emails.Sent);
    }

    [TestMethod]
    public async Task RequestLink_ManyAtOnce_SendsThree()
    {
        await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => RequestAsync(_client, Email)));

        Assert.HasCount(3, _api.Emails.Sent);
    }

    [TestMethod]
    public async Task RequestLink_AfterThreeFailedSends_StillSends()
    {
        _api.Emails.IsDown = true;
        for (var request = 0; request < 3; request++)
        {
            Assert.AreEqual(HttpStatusCode.ServiceUnavailable, (await RequestAsync(_client, Email)).StatusCode);
        }

        _api.Emails.IsDown = false;
        await RequestAsync(_client, Email);

        Assert.ContainsSingle(_api.Emails.Sent);
    }

    [TestMethod]
    public async Task RequestLink_ProviderNeverAnswers_GivesUpAndForgetsTheLink()
    {
        var clock = new ImpatientClock();
        await using var api = _api.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddSingleton<TimeProvider>(clock)));
        _api.Emails.Answer = new TaskCompletionSource();
        var client = api.CreateClient(new() { BaseAddress = new Uri("https://localhost") });

        var response = await RequestAsync(client, Email);

        Assert.AreEqual(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.AreEqual(TimeSpan.FromSeconds(15), clock.LastWait);
        await using var db = _api.CreateContext();
        Assert.IsFalse(await db.LoginLinks.AnyAsync(CancellationToken));
    }

    [TestMethod]
    public async Task RequestLink_PersonClosesThePage_StillSends()
    {
        _api.Emails.Answer = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken);
        var request = _client.PostAsJsonAsync("/api/auth/magic-link", new { email = Email }, leaving.Token);
        await _api.Emails.Started.Task.WaitAsync(TimeSpan.FromSeconds(10), CancellationToken);

        await leaving.CancelAsync();
        await Task.Delay(TimeSpan.FromMilliseconds(200), CancellationToken);
        _api.Emails.Answer.SetResult();
        await Assert.ThrowsAsync<OperationCanceledException>(() => request);

        var sent = Assert.ContainsSingle(_api.Emails.Sent);
        Assert.AreEqual(HttpStatusCode.NoContent, (await VerifyAsync(_client, sent.Token)).StatusCode);
    }

    [TestMethod]
    public async Task RequestLink_ProviderFails_NeverLogsTheEmail()
    {
        var logs = new RecordingLoggerProvider();
        await using var api = _api.WithWebHostBuilder(builder => builder.ConfigureLogging(logging =>
            logging.AddProvider(logs)));
        _api.Emails.IsDown = true;

        await RequestAsync(api.CreateClient(new() { BaseAddress = new Uri("https://localhost") }), Email);

        var written = string.Join('\n', logs.Lines);
        Assert.Contains($"The login e-mail could not be sent: {nameof(HttpRequestException)}.", written);
        Assert.DoesNotContain(Email, written);
    }

    [TestMethod]
    public async Task RequestLink_AfterSigningInThreeTimes_StillSends()
    {
        for (var signIn = 0; signIn < 3; signIn++)
        {
            await _api.CreateSignedInClientAsync(Email, CancellationToken);
        }

        await RequestAsync(_client, Email);

        Assert.HasCount(4, _api.Emails.Sent);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("ana")]
    [DataRow("Ana <ana@example.com>")]
    [DataRow("ana@example.com\r\nBcc: x@example.com")]
    public async Task RequestLink_MalformedEmail_Returns400(string email)
    {
        var response = await RequestAsync(_client, email);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.IsEmpty(_api.Emails.Sent);
    }

    [TestMethod]
    public async Task RequestLink_TooManyFromSameIp_Returns429()
    {
        await using var api = await ApiFactory.CreateAsync(CancellationToken, requestsPerMinute: 2);
        var client = api.CreateBrowser();
        await RequestAsync(client, "a@example.com");
        await RequestAsync(client, "b@example.com");

        var response = await RequestAsync(client, "c@example.com");

        Assert.AreEqual(HttpStatusCode.TooManyRequests, response.StatusCode);
    }

    [TestMethod]
    public async Task Logout_ClearsSession()
    {
        var client = await _api.CreateSignedInClientAsync(Email, CancellationToken);

        var response = await client.PostAsync("/api/auth/logout", content: null, CancellationToken);

        Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode);
        var me = await client.GetAsync("/api/auth/me", CancellationToken);
        Assert.AreEqual(HttpStatusCode.Unauthorized, me.StatusCode);
    }

    [TestMethod]
    public async Task Me_AccountNoLongerExists_Returns401()
    {
        var client = await _api.CreateSignedInClientAsync(Email, CancellationToken);
        await using var db = _api.CreateContext();
        await db.Users.ExecuteDeleteAsync(CancellationToken);

        var response = await client.GetAsync("/api/auth/me", CancellationToken);

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    [DataRow(ApiFactory.WebOrigin, true)]
    [DataRow("https://evil.test", false)]
    public async Task Cors_OnlyWebOriginIsAllowed(string origin, bool allowed)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health");
        request.Headers.Add("Origin", origin);

        var response = await _client.SendAsync(request, CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual(allowed, response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    private Task<HttpResponseMessage> RequestAsync(HttpClient client, string email) =>
        client.PostAsJsonAsync("/api/auth/magic-link", new { email }, CancellationToken);

    private Task<HttpResponseMessage> VerifyAsync(HttpClient client, string token) =>
        client.PostAsJsonAsync("/api/auth/magic-link/verify", new { token }, CancellationToken);
}
