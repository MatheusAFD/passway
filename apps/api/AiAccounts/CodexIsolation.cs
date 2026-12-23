using Passway.Api.Tutor;

namespace Passway.Api.AiAccounts;

internal static class CodexIsolation
{
    public const string TokenVariable = "PASSWAY_TOOLS_TOKEN";

    private const int ToolTimeoutSeconds = 200;

    private static readonly string[] DisabledFeatures =
    [
        "shell_tool",
        "unified_exec",
        "view_image",
        "image_generation",
        "standalone_web_search",
        "apps",
        "plugins",
        "tool_suggest",
        "hooks",
        "memories",
        "goals",
        "multi_agent",
        "multi_agent_v2",
        "agent_message_board",
        "code_mode",
        "code_mode_only",
        "config_tools",
        "request_permissions_tool",
        "send_message_to_user_async",
        "skill_mcp_dependency_install",
        "multi_env_copy_file",
        "token_budget",
        "sleep_tool",
    ];

    public static IReadOnlyList<string> Arguments { get; } =
    [
        "-c",
        "model_provider=openai",
        .. DisabledFeatures.SelectMany(feature => new[] { "--disable", feature }),
        "app-server",
    ];

    public static object CreateThread(
        TutorPrompt prompt,
        IEnumerable<string> personalServers,
        string toolsUrl) => new
        {
            modelProvider = "openai",
            ephemeral = true,
            sandbox = "read-only",
            approvalPolicy = "never",
            environments = Array.Empty<object>(),
            baseInstructions = prompt.Instructions,
            developerInstructions = string.Empty,
            config = CreateConfig(
                prompt.CanSearchWeb,
                CreateServers(prompt.Tools, personalServers, toolsUrl)),
        };

    private static object CreateConfig(bool canSearchWeb, Dictionary<string, object> servers) => new
    {
        web_search = canSearchWeb ? "live" : "disabled",
        project_doc_max_bytes = 0,
        notify = Array.Empty<string>(),
        include_environment_context = false,
        include_permissions_instructions = false,
        include_apps_instructions = false,
        include_collaboration_mode_instructions = false,
        agents = Off,
        memories = new { use_memories = false, generate_memories = false },
        skills = new { include_instructions = false, bundled = Off },
        cloud = new { skills = Off },
        orchestrator = new { mcp = Off },
        tools = new { update_plan = Off, experimental_request_user_input = Off },
        mcp_servers = servers,
    };

    private static object Off { get; } = new { enabled = false };

    private static Dictionary<string, object> CreateServers(
        IReadOnlyList<TutorTool> tools,
        IEnumerable<string> personalServers,
        string toolsUrl)
    {
        var servers = personalServers.ToDictionary(name => name, _ => Off);
        if (tools.Count > 0)
        {
            servers[TutorToolSession.ServerName] = CreateStudyServer(tools, toolsUrl);
        }

        return servers;
    }

    private static object CreateStudyServer(IReadOnlyList<TutorTool> tools, string toolsUrl) => new
    {
        url = toolsUrl,
        bearer_token_env_var = TokenVariable,
        enabled = true,
        required = true,
        enabled_tools = tools.Select(tool => tool.Name),
        tool_timeout_sec = ToolTimeoutSeconds,
        default_tools_approval_mode = "approve",
        omit_tools_from = new[] { "deferred", "code_mode" },
    };
}
