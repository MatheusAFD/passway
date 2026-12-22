using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Passway.Api.Email;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class ResendEmailSenderTests(TestContext testContext)
{
    [TestMethod]
    public async Task SendAsync_PostsPlainTextEmailWithApiKey()
    {
        using var handler = new RecordingHandler(HttpStatusCode.OK);

        await CreateSender(handler).SendAsync("ana@example.com", "Assunto", "Corpo", testContext.CancellationToken);

        Assert.AreEqual("https://api.resend.com/emails", handler.Request!.RequestUri!.ToString());
        Assert.AreEqual("Bearer test-key", handler.Request.Headers.Authorization!.ToString());
        Assert.IsNotEmpty(handler.Request.Headers.UserAgent);
        var body = JsonDocument.Parse(handler.Body!).RootElement;
        Assert.AreEqual("Passway <passway@example.com>", body.GetProperty("from").GetString());
        Assert.AreEqual("ana@example.com", body.GetProperty("to").GetString());
        Assert.AreEqual("Assunto", body.GetProperty("subject").GetString());
        Assert.AreEqual("Corpo", body.GetProperty("text").GetString());
    }

    [TestMethod]
    public async Task SendAsync_ProviderRejects_Throws()
    {
        using var handler = new RecordingHandler(HttpStatusCode.Forbidden);

        await Assert.ThrowsExactlyAsync<HttpRequestException>(
            () => CreateSender(handler).SendAsync("ana@example.com", "A", "B", testContext.CancellationToken));
    }

    private static ResendEmailSender CreateSender(HttpMessageHandler handler) =>
        new(
            new HttpClient(handler),
            Options.Create(new EmailOptions
            {
                Provider = EmailProvider.Resend,
                From = "Passway <passway@example.com>",
                ResendApiKey = "test-key",
            }));

    private sealed class RecordingHandler(HttpStatusCode status) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Request = request;
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status);
        }
    }
}
