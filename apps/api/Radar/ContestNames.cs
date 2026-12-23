namespace Passway.Api.Radar;

internal static class ContestNames
{
    public static TEnum? Read<TEnum>(string? name)
        where TEnum : struct, Enum =>
        Enum.GetNames<TEnum>().Contains(name, StringComparer.OrdinalIgnoreCase)
            ? Enum.Parse<TEnum>(name!, ignoreCase: true)
            : null;
}
