namespace Enigma.WorkTracker.Assistant.UnitTests;

/// <summary>Output lines of Claude Code 2.1.346, as probed on the build machine (see the plan's verified facts).</summary>
internal static class Fixtures
{
    public const string Init = """{"type":"system","subtype":"init","session_id":"a2ea0000-0000-0000-0000-000000000001","tools":["mcp__worktracker__create_task"],"mcp_servers":[{"name":"worktracker","status":"connected","source":"dynamic"}],"model":"claude-haiku-5-5","apiKeySource":"none","claude_code_version":"2.1.346"}""";

    /// <summary>The <c>init</c> line of a turn whose process held an <c>ANTHROPIC_API_KEY</c>.</summary>
    public const string InitWithApiKey = """{"type":"system","subtype":"init","session_id":"a2ea0000-0000-0000-0000-000000000001","tools":["mcp__worktracker__create_task"],"mcp_servers":[{"name":"worktracker","status":"connected","source":"dynamic"}],"model":"claude-haiku-5-5","apiKeySource":"ANTHROPIC_API_KEY","claude_code_version":"2.1.346"}""";

    public const string Status = """{"type":"system","subtype":"status","status":"requesting","session_id":"a2ea0000-0000-0000-0000-000000000001"}""";

    public const string MessageStart = """{"type":"stream_event","event":{"type":"message_start"},"session_id":"a2ea0000-0000-0000-0000-000000000001","parent_tool_use_id":null}""";

    public const string TextDelta = """{"type":"stream_event","event":{"type":"content_block_delta","index":0,"delta":{"type":"text_delta","text":"pong one"}},"session_id":"a2ea0000-0000-0000-0000-000000000001"}""";

    public const string ToolUseStart = """{"type":"stream_event","event":{"type":"content_block_start","index":0,"content_block":{"type":"tool_use","id":"toolu_01A","name":"mcp__worktracker__create_task","input":{}}}}""";

    public const string InputJsonDelta = """{"type":"stream_event","event":{"type":"content_block_delta","index":0,"delta":{"type":"input_json_delta","partial_json":"{\"title\": \"Probe task"}}}""";

    public const string AssistantToolUse = """{"type":"assistant","message":{"role":"assistant","content":[{"type":"tool_use","id":"toolu_01A","name":"mcp__worktracker__create_task","input":{"title":"Probe task"}}]},"session_id":"a2ea0000-0000-0000-0000-000000000001"}""";

    public const string UserToolResultBlocks = """{"type":"user","message":{"role":"user","content":[{"tool_use_id":"toolu_01A","type":"tool_result","content":[{"type":"text","text":"{\"id\": \"1111\"}"}]}]},"session_id":"a2ea0000-0000-0000-0000-000000000001"}""";

    public const string RateLimit = """{"type":"rate_limit_event","rate_limit_info":{"status":"allowed","rateLimitType":"five_hour","unifiedWindows":{"five_hour":{"utilization":0.02,"status":"allowed"},"seven_day":{"utilization":0.13,"status":"allowed"}}}}""";

    public const string Result = """{"type":"result","subtype":"success","is_error":false,"result":"done","session_id":"a2ea0000-0000-0000-0000-000000000001","num_turns":2,"duration_ms":1717,"permission_denials":[]}""";

    /// <summary>The <c>result</c> line of a turn whose API key Anthropic refused, as Claude Code 2.1.358 writes it.</summary>
    public const string ResultRefusedKey = """{"type":"result","subtype":"success","is_error":true,"api_error_status":401,"duration_ms":312,"duration_api_ms":0,"num_turns":1,"result":"Invalid API key · Fix external API key","session_id":"a2ea0000-0000-0000-0000-000000000001","total_cost_usd":0,"permission_denials":[]}""";
}
