namespace Passway.Api;

internal sealed class DatabaseOptions
{
    public const string Section = "ConnectionStrings";

    public string Default { get; init; } = string.Empty;
}
