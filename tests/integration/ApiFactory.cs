using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;
using Passway.Api.AiAccounts;
using Passway.Api.Email;
using Passway.Api.Tutor;
using Passway.Data;
using Passway.Data.Entities;

namespace Passway.Integration.Tests;

public sealed class ApiFactory(
    string connectionString,
    int requestsPerMinute = 1000,
    bool usesSubscriptions = false) : WebApplicationFactory<Program>
{
    public const string WebOrigin = "https://web.test";

    public FakeClock Clock { get; } = new();

    public FakeEmailSender Emails { get; } = new();

    public FakeTutorModel Tutor { get; } = new();

    public IReadOnlyDictionary<AiProvider, FakeAiAccount> Accounts { get; } =
        Enum.GetValues<AiProvider>().ToDictionary(provider => provider, _ => new FakeAiAccount());

    public IReadOnlyDictionary<AiProvider, FakeTutorModel> SubscriptionTutors { get; } =
        Enum.GetValues<AiProvider>().ToDictionary(provider => provider, _ => new FakeTutorModel());

    public static async Task<ApiFactory> CreateAsync(
        CancellationToken cancellationToken,
        int requestsPerMinute = 1000,
        bool usesSubscriptions = false) =>
        new(await PostgresServer.CreateDatabaseAsync(cancellationToken), requestsPerMinute, usesSubscriptions);

    public AppDbContext CreateContext() => PostgresServer.CreateContext(connectionString);

    public HttpClient CreateBrowser() => CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false,
    });

    public async Task<string> RequestTokenAsync(
        HttpClient client,
        string email,
        CancellationToken cancellationToken)
    {
        var response = await client.PostAsJsonAsync("/api/auth/magic-link", new { email }, cancellationToken);
        response.EnsureSuccessStatusCode();
        return Emails.Sent.Last(sent => string.Equals(sent.To, email, StringComparison.OrdinalIgnoreCase)).Token;
    }

    public async Task<HttpClient> CreateSignedInClientAsync(
        string email,
        CancellationToken cancellationToken)
    {
        var client = CreateBrowser();
        var token = await RequestTokenAsync(client, email, cancellationToken);
        var response = await client.PostAsJsonAsync("/api/auth/magic-link/verify", new { token }, cancellationToken);
        response.EnsureSuccessStatusCode();
        return client;
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await using var connection = new NpgsqlConnection(connectionString);
        NpgsqlConnection.ClearPool(connection);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", connectionString);
        builder.UseSetting("AllowedOrigins:0", WebOrigin);
        builder.UseSetting("Auth:WebBaseUrl", WebOrigin);
        builder.UseSetting("Email:Provider", "Smtp");
        builder.UseSetting("Email:From", "Passway <passway@web.test>");
        builder.UseSetting("Tutor:Provider", "Sample");
        builder.UseSetting("Auth:RequestsPerMinute", $"{requestsPerMinute}");
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<TimeProvider>(Clock);
            services.AddSingleton<IEmailSender>(Emails);
            if (!usesSubscriptions)
            {
                services.AddSingleton<ITutorModel>(Tutor);
            }
        });
        if (usesSubscriptions)
        {
            UseSubscriptions(builder);
        }
    }

    private void UseSubscriptions(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environments.Development);
        builder.UseSetting("Tutor:Provider", "Subscription");
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<ICommandRunner, UninstalledCommandRunner>();
            foreach (var provider in Enum.GetValues<AiProvider>())
            {
                services.AddKeyedSingleton<IAiAccount>(provider, Accounts[provider]);
                services.AddKeyedSingleton<ITutorModel>(provider, SubscriptionTutors[provider]);
            }
        });
    }
}
