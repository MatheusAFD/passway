using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Passway.Api.Email;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class ResendEmailSenderTests(TestContext testContext)
{
    private const string Recipient = "ana@example.com";

    [TestMethod]
    public async Task SendAsync_PostsPlainTextEmailWithApiKey()
    {
        using var handler = new RecordingHandler(HttpStatusCode.OK, new { id = Guid.NewGuid() });

        await SendAsync(handler, testContext.CancellationToken);

        Assert.AreEqual(HttpMethod.Post, handler.Request!.Method);
        Assert.AreEqual("https://api.resend.com/emails", handler.Request.RequestUri!.ToString());
        Assert.AreEqual("Bearer test-key", handler.Request.Headers.Authorization!.ToString());
        Assert.IsNotEmpty(handler.Request.Headers.UserAgent);
        using var body = JsonDocument.Parse(handler.Body!);
        var email = body.RootElement;
        Assert.AreEqual("Passway <passway@example.com>", email.GetProperty("from").GetString());
        Assert.AreEqual(Recipient, email.GetProperty("to").EnumerateArray().Single().GetString());
        Assert.AreEqual("Assunto", email.GetProperty("subject").GetString());
        Assert.AreEqual("Corpo", email.GetProperty("text").GetString());
    }

    [TestMethod]
    public async Task SendAsync_ProviderRejects_ThrowsWithoutTheRecipient()
    {
        using var handler = new RecordingHandler(HttpStatusCode.Forbidden, new
        {
            statusCode = 403,
            name = "validation_error",
            message = $"You can not send e-mails to {Recipient}.",
        });

        var exception = await Assert.ThrowsExactlyAsync<HttpRequestException>(
            () => SendAsync(handler, testContext.CancellationToken));

        Assert.AreEqual(HttpStatusCode.Forbidden, exception.StatusCode);
        Assert.DoesNotContain(Recipient, exception.ToString());
    }

    [TestMethod]
    public async Task SendAsync_ErrorIsNotJson_Throws()
    {
        using var handler = new RecordingHandler(HttpStatusCode.BadGateway, body: null);

        var exception = await Assert.ThrowsExactlyAsync<HttpRequestException>(
            () => SendAsync(handler, testContext.CancellationToken));

        Assert.AreEqual(HttpStatusCode.BadGateway, exception.StatusCode);
    }

    [TestMethod]
    public async Task SendAsync_Cancelled_ThrowsOperationCanceled()
    {
        using var handler = new RecordingHandler(HttpStatusCode.OK, new { id = Guid.NewGuid() });
        using var cancellation = new CancellationTokenSource();
        handler.OnRequest = cancellation.Cancel;

        await Assert.ThrowsAsync<OperationCanceledException>(() => SendAsync(handler, cancellation.Token));
    }

    private static async Task SendAsync(RecordingHandler handler, CancellationToken cancellationToken)
    {
        await using var factory = new WebApplicationFactory<Program>();
        await using var api = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:Default", "Host=localhost;Database=never-opened");
            builder.UseSetting("AllowedOrigins:0", ApiFactory.WebOrigin);
            builder.UseSetting("Auth:WebBaseUrl", ApiFactory.WebOrigin);
            builder.UseSetting("Email:From", "Passway <passway@example.com>");
            builder.UseSetting("Email:ResendApiKey", "test-key");
            builder.UseSetting("Tutor:Provider", "Sample");
            builder.ConfigureTestServices(services => services.ConfigureHttpClientDefaults(
                client => client.ConfigurePrimaryHttpMessageHandler(() => handler)));
        });
        await using var scope = api.Services.CreateAsyncScope();
        var sender = scope.ServiceProvider.GetRequiredService<IEmailSender>();

        await sender.SendAsync(Recipient, "Assunto", "Corpo", cancellationToken);
    }

    private sealed class RecordingHandler(HttpStatusCode status, object? body) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        public string? Body { get; private set; }

        public Action? OnRequest { get; set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Request = request;
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            OnRequest?.Invoke();
            cancellationToken.ThrowIfCancellationRequested();
            return new HttpResponseMessage(status)
            {
                Content = body is null ? new StringContent("Bad gateway") : JsonContent.Create(body),
            };
        }
    }
}
