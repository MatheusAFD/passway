namespace Passway.Api.Tutor;

public enum TutorProvider
{
    Sample,
    Anthropic,
    Subscription,
}

public sealed class TutorOptions
{
    public const string Section = "Tutor";

    public TutorProvider Provider { get; init; } = TutorProvider.Anthropic;

    public string AnthropicApiKey { get; init; } = string.Empty;

    public string Model { get; init; } = "claude-sonnet-5-6";

    public string ToolsUrl { get; init; } = "http://localhost:4000/mcp/tutor";

    public Dictionary<string, string> Programs { get; init; } = [];

    public int TurnsPerMinute { get; init; } = 10;

    public int TurnsPerDay { get; init; } = 50;
}
