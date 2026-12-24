using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Passway.Data;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class ErrorResponseTests(TestContext testContext)
{
    private const string Goal = "/api/study-goal";
    private const string Routine = "/api/study-plan/routine";
    private const string MockExams = "/api/mock-exams";
    private const string NextQuestion = "/api/practice/questions/next";
    private const string MagicLink = "/api/auth/magic-link";
    private const string ValidLogin = """{"email":"bia@example.com"}""";

    private ApiFactory _api = null!;
    private HttpClient _client = null!;

    private CancellationToken Token => testContext.CancellationToken;

    [TestInitialize]
    public async Task StartAsync()
    {
        _api = await ApiFactory.CreateAsync(Token);
        await SampleData.LoadAsync(_api, Token);
        _client = await _api.CreateSignedInClientAsync("ana@example.com", Token);
        await AssertSuccessAsync(await SendAsync(_client, "PUT", Goal, """{"examNoticeSlug":"court"}"""));
    }

    [TestCleanup]
    public async Task StopAsync() => await _api.DisposeAsync();

    [TestMethod]
    [DataRow("PUT", Goal, """{"examNoticeSlug":"\u0000"}""")]
    [DataRow("PUT", Routine, """{"availability":[null],"restrictions":[]}""")]
    [DataRow("PUT", Routine, """{"availability":[],"restrictions":[null]}""")]
    [DataRow("PUT", Routine, """{"availability":[{"dayOfWeek":"Monday, Tuesday","startsAt":"10:00:00","endsAt":"12:00:00"}],"restrictions":[]}""")]
    [DataRow("POST", MockExams, """{"kind":99,"questionCount":30}""")]
    [DataRow("POST", MockExams, """{"kind":"FullExam"}""")]
    [DataRow("POST", MockExams, """{"kind":"FullExam","examNoticeSlug":"\u0000"}""")]
    [DataRow("GET", $"{NextQuestion}?subject=%00", null)]
    [DataRow("GET", $"{NextQuestion}?topic=%00", null)]
    [DataRow("GET", $"{NextQuestion}?mode=99", null)]
    [DataRow("GET", $"{NextQuestion}?mode=x", null)]
    [DataRow("GET", $"{NextQuestion}?after=x", null)]
    [DataRow("PUT", Goal, "{}")]
    [DataRow("PUT", Goal, "{broken")]
    [DataRow("PUT", Goal, null)]
    public async Task MalformedInput_Returns400(string method, string url, string? body)
    {
        var response = await SendAsync(_client, method, url, body);

        await AssertProblemAsync(HttpStatusCode.BadRequest, response);
    }

    [TestMethod]
    [DataRow("application/json")]
    [DataRow("text/html")]
    [DataRow("image/png")]
    [DataRow(null)]
    public async Task AnyError_WhateverTheClientAccepts_IsProblemJson(string? accept)
    {
        var visitor = _api.CreateBrowser();

        await AssertProblemAsync(HttpStatusCode.Unauthorized, await SendAsync(visitor, "GET", Goal, null, accept));
        await AssertProblemAsync(HttpStatusCode.BadRequest, await SendAsync(_client, "PUT", Goal, "{}", accept));
        await AssertProblemAsync(
            HttpStatusCode.BadRequest,
            await SendAsync(_client, "POST", MagicLink, """{"email":"x"}""", accept));
        await AssertProblemAsync(
            HttpStatusCode.BadRequest,
            await SendAsync(_client, "PUT", Goal, """{"examNoticeSlug":"\u0000"}""", accept));
        await AssertProblemAsync(
            HttpStatusCode.NotFound,
            await SendAsync(_client, "PUT", Goal, """{"examNoticeSlug":"nope"}""", accept));
        await AssertProblemAsync(HttpStatusCode.NotFound, await SendAsync(_client, "GET", "/api/nope", null, accept));
        await AssertProblemAsync(HttpStatusCode.MethodNotAllowed, await SendAsync(_client, "DELETE", Goal, null, accept));
        await AssertProblemAsync(
            HttpStatusCode.UnsupportedMediaType,
            await SendAsync(_client, "PUT", Goal, "examNoticeSlug=court", accept, "text/plain"));

        _api.Emails.IsDown = true;
        await AssertProblemAsync(
            HttpStatusCode.ServiceUnavailable,
            await SendAsync(visitor, "POST", MagicLink, ValidLogin, accept));

        await BreakLoginLinksAsync();
        await AssertProblemAsync(
            HttpStatusCode.InternalServerError,
            await SendAsync(visitor, "POST", MagicLink, ValidLogin, accept));
    }

    [TestMethod]
    [DataRow("application/json")]
    [DataRow("text/html")]
    public async Task InvalidField_IsNamedInTheErrors(string accept)
    {
        var response = await SendAsync(_client, "PUT", Goal, """{"examNoticeSlug":"\u0000"}""", accept);

        await AssertProblemAsync(HttpStatusCode.BadRequest, response);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Token));
        var field = Assert.ContainsSingle(problem.RootElement.GetProperty("errors").EnumerateObject());
        Assert.AreEqual("examNoticeSlug", field.Name, ignoreCase: true);
    }

    [TestMethod]
    [DataRow("application/json")]
    [DataRow("text/html")]
    public async Task TooManyRequests_IsProblemJson(string accept)
    {
        await using var api = await ApiFactory.CreateAsync(Token, requestsPerMinute: 1);
        var visitor = api.CreateBrowser();
        await AssertSuccessAsync(await SendAsync(visitor, "POST", MagicLink, ValidLogin));

        var response = await SendAsync(visitor, "POST", MagicLink, ValidLogin, accept);

        await AssertProblemAsync(HttpStatusCode.TooManyRequests, response);
    }

    [TestMethod]
    [DataRow("application/json")]
    [DataRow("text/html")]
    public async Task Errors_InDevelopment_KeepStatusAndFormat(string accept)
    {
        var visitor = _api
            .WithWebHostBuilder(builder => builder.UseEnvironment(Environments.Development))
            .CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

        await AssertProblemAsync(
            HttpStatusCode.BadRequest,
            await SendAsync(visitor, "POST", MagicLink, "{broken", accept));

        _api.Emails.IsDown = true;
        await AssertProblemAsync(
            HttpStatusCode.ServiceUnavailable,
            await SendAsync(visitor, "POST", MagicLink, ValidLogin, accept));

        await BreakLoginLinksAsync();
        await AssertProblemAsync(
            HttpStatusCode.InternalServerError,
            await SendAsync(visitor, "POST", MagicLink, ValidLogin, accept));
    }

    [TestMethod]
    public async Task UnexpectedError_SaysNothingAboutTheDatabase()
    {
        await BreakLoginLinksAsync();

        var response = await SendAsync(_api.CreateBrowser(), "POST", MagicLink, ValidLogin);

        await AssertProblemAsync(HttpStatusCode.InternalServerError, response);
        Assert.DoesNotContain("LoginLinks", await response.Content.ReadAsStringAsync(Token));
    }

    [TestMethod]
    public async Task DatabaseIsDown_Returns503()
    {
        await using var api = new ApiFactory("Host=localhost;Port=1;Database=never-opened;Username=x;Password=x");

        var response = await SendAsync(api.CreateBrowser(), "POST", MagicLink, ValidLogin);

        await AssertProblemAsync(HttpStatusCode.ServiceUnavailable, response);
    }

    [TestMethod]
    public async Task DatabaseIsSlow_Returns503AndSavesNothing()
    {
        var client = _api
            .WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
                services.ConfigureDbContext<AppDbContext>(options =>
                    options.UseNpgsql(npgsql => npgsql.CommandTimeout(1)))))
            .CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        await SignInAsync(client);
        await using var db = _api.CreateContext();
        await using var transaction = await db.Database.BeginTransactionAsync(Token);
        await db.Users.ExecuteUpdateAsync(setters => setters.SetProperty(user => user.Email, user => user.Email), Token);

        var response = await SendAsync(client, "DELETE", "/api/study-goals/court", null);

        await AssertProblemAsync(HttpStatusCode.ServiceUnavailable, response);
        await transaction.RollbackAsync(Token);
        Assert.AreEqual(1, await db.StudyGoals.CountAsync(Token));
    }

    [TestMethod]
    public async Task DatabaseCommands_GiveUpAfterTenSeconds()
    {
        await using var scope = _api.Services.CreateAsyncScope();

        var timeout = scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.GetCommandTimeout();

        Assert.AreEqual(10, timeout);
    }

    private async Task SignInAsync(HttpClient client)
    {
        var token = await _api.RequestTokenAsync(client, "ana@example.com", Token);
        await AssertSuccessAsync(
            await SendAsync(client, "POST", $"{MagicLink}/verify", JsonSerializer.Serialize(new { token })));
    }

    private async Task BreakLoginLinksAsync()
    {
        await using var db = _api.CreateContext();
        await db.Database.ExecuteSqlAsync($"""ALTER TABLE "LoginLinks" RENAME TO "Broken" """, Token);
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpClient client,
        string method,
        string url,
        string? body,
        string? accept = null,
        string contentType = "application/json")
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), url);
        if (body is not null)
        {
            request.Content = new StringContent(body, Encoding.UTF8, contentType);
        }

        if (accept is not null)
        {
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(accept));
        }

        return await client.SendAsync(request, Token);
    }

    private async Task AssertSuccessAsync(HttpResponseMessage response) =>
        Assert.IsTrue(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync(Token));

    private async Task AssertProblemAsync(HttpStatusCode expected, HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync(Token);
        var request = $"{response.RequestMessage!.Method} {response.RequestMessage.RequestUri}: {body}";
        Assert.AreEqual(expected, response.StatusCode, request);
        Assert.AreEqual("application/problem+json", response.Content.Headers.ContentType?.MediaType, request);
        using var problem = JsonDocument.Parse(body);
        Assert.AreEqual((int)expected, problem.RootElement.GetProperty("status").GetInt32(), request);
        Assert.IsNotEmpty(problem.RootElement.GetProperty("title").GetString()!, request);
    }
}
