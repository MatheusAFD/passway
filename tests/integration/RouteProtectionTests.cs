using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class RouteProtectionTests(TestContext testContext)
{
    private static readonly string[] OpenRoutes =
    [
        "GET /health",
        "POST /api/auth/logout",
        "POST /api/auth/magic-link",
        "POST /api/auth/magic-link/verify",
    ];

    private ApiFactory _api = null!;

    private CancellationToken Token => testContext.CancellationToken;

    [TestInitialize]
    public async Task StartAsync() => _api = await ApiFactory.CreateAsync(Token);

    [TestCleanup]
    public async Task StopAsync() => await _api.DisposeAsync();

    [TestMethod]
    public async Task EveryRoute_WithoutLogin_Returns401UnlessItIsOpenOnPurpose()
    {
        var client = _api.CreateBrowser();
        var answeredRoutes = new List<string>();
        var routes = _api.Services.GetServices<EndpointDataSource>()
            .SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>()
            .SelectMany(
                endpoint => endpoint.Metadata.GetRequiredMetadata<HttpMethodMetadata>().HttpMethods,
                (endpoint, method) => (Method: method, Pattern: endpoint.RoutePattern.RawText!.TrimEnd('/')));

        foreach (var (method, pattern) in routes)
        {
            using var request = new HttpRequestMessage(new HttpMethod(method), FillParameters(pattern));
            if (method is "POST" or "PUT")
            {
                request.Content = JsonContent.Create(new { });
            }

            var response = await client.SendAsync(request, Token);
            if (response.StatusCode != HttpStatusCode.Unauthorized)
            {
                answeredRoutes.Add($"{method} {pattern}");
            }
        }

        CollectionAssert.AreEquivalent(OpenRoutes, answeredRoutes);
    }

    [TestMethod]
    public async Task UnknownRoute_WithoutLogin_Returns401()
    {
        var response = await _api.CreateBrowser().GetAsync("/api/forgotten", Token);

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static string FillParameters(string pattern) => pattern
        .Replace("{id:guid}", $"{Guid.Empty}", StringComparison.Ordinal)
        .Replace("{position:int}", "1", StringComparison.Ordinal)
        .Replace("{date}", "2027-03-01", StringComparison.Ordinal)
        .Replace("{slug}", "court", StringComparison.Ordinal);
}
