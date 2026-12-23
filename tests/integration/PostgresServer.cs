using Microsoft.EntityFrameworkCore;
using Npgsql;
using Passway.Data;
using Testcontainers.PostgreSql;

namespace Passway.Integration.Tests;

[TestClass]
public static class PostgresServer
{
    private const string TemplateDatabase = "passway_template";

    private static readonly PostgreSqlContainer Container =
        new PostgreSqlBuilder("postgres:17-alpine").Build();

    [AssemblyInitialize]
    public static async Task StartAsync(TestContext context)
    {
        await Container.StartAsync(context.CancellationToken);
        await ExecuteAsync($"CREATE DATABASE {TemplateDatabase}", context.CancellationToken);

        await using var db = CreateContext(ConnectionStringFor(TemplateDatabase, pooling: false));
        await db.Database.MigrateAsync(context.CancellationToken);
    }

    [AssemblyCleanup]
    public static async Task StopAsync() => await Container.DisposeAsync();

    public static Task<string> CreateDatabaseAsync(CancellationToken cancellationToken) =>
        CreateDatabaseAsync($"TEMPLATE {TemplateDatabase} STRATEGY FILE_COPY", cancellationToken);

    public static Task<string> CreateEmptyDatabaseAsync(CancellationToken cancellationToken) =>
        CreateDatabaseAsync(options: "", cancellationToken);

    public static AppDbContext CreateContext(string connectionString) =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connectionString).Options);

    private static async Task<string> CreateDatabaseAsync(string options, CancellationToken cancellationToken)
    {
        var name = $"test_{Guid.NewGuid():N}";
        await ExecuteAsync($"CREATE DATABASE {name} {options}", cancellationToken);
        return ConnectionStringFor(name, pooling: true);
    }

    private static string ConnectionStringFor(string database, bool pooling) =>
        new NpgsqlConnectionStringBuilder(Container.GetConnectionString())
        {
            Database = database,
            Pooling = pooling,
            MaxPoolSize = 5,
        }.ConnectionString;

    private static async Task ExecuteAsync(string sql, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(Container.GetConnectionString());
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
