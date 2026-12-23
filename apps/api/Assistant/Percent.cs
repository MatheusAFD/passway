namespace Passway.Api.Assistant;

internal static class Percent
{
    public static decimal? Of(decimal part, decimal total) =>
        total == 0 ? null : Math.Round(part / total * 100, MidpointRounding.AwayFromZero);
}
