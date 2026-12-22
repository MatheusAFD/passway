namespace Passway.Api;

internal static class SaoPauloTime
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    public static DateTime GetSaoPauloNow(this TimeProvider clock) => clock.GetUtcNow().ToSaoPaulo();

    public static DateOnly GetSaoPauloToday(this TimeProvider clock) =>
        DateOnly.FromDateTime(clock.GetSaoPauloNow());

    public static DateTime ToSaoPaulo(this DateTimeOffset instant) =>
        TimeZoneInfo.ConvertTime(instant, Zone).DateTime;
}
