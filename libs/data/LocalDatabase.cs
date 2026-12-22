namespace Passway.Data;

public static class LocalDatabase
{
    private const string ConnectionStringVariable = "ConnectionStrings__Default";

    private const string Development =
        "Host=localhost;Port=5433;Database=passway;Username=postgres;Password=postgres";

    public static string ConnectionString =>
        Environment.GetEnvironmentVariable(ConnectionStringVariable) ?? Development;
}
