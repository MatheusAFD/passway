namespace Passway.Api.Radar;

public sealed class RadarOptions
{
    public const string Section = "Radar";

    public int SearchesPerDay { get; init; } = 10;
}
