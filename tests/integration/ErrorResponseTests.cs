using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;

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
            HttpStatusCode.InternalServerError,
            await SendAsync(visitor, "POST", MagicLink, ValidLogin, accept));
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
