namespace Rumo.Data;

public static class LocalDatabase
{
    public const string ConnectionStringVariable = "ConnectionStrings__Default";

    private const string Development =
        "Host=localhost;Port=5433;Database=rumo;Username=postgres;Password=postgres";

    public static string ConnectionString =>
        Environment.GetEnvironmentVariable(ConnectionStringVariable) ?? Development;
}
