using System.Collections.Generic;
using Enigma.WorkTracker.Assistant.Cli;
using Xunit;

namespace Enigma.WorkTracker.Assistant.UnitTests.Cli;

public sealed class ClaudeStreamParserTests
{
    [Fact]
    public void Init_YieldsSessionInitialized()
    {
        SessionInitialized init = Assert.IsType<SessionInitialized>(Assert.Single(new ClaudeStreamParser().Parse(Fixtures.Init)));

        Assert.Equal("a2ea0000-0000-0000-0000-000000000001", init.SessionId);
        Assert.Equal("claude-haiku-5-5", init.Model);
        Assert.Equal("none", init.ApiKeySource);
        Assert.Equal([new McpServerState("worktracker", "connected")], init.McpServers);
    }

    [Fact]
    public void Init_WithAFailedServer_ReportsIt()
    {
        const string line = """{"type":"system","subtype":"init","session_id":"s","mcp_servers":[{"name":"worktracker","status":"failed"}]}""";

        SessionInitialized init = Assert.IsType<SessionInitialized>(Assert.Single(new ClaudeStreamParser().Parse(line)));

        Assert.Equal([new McpServerState("worktracker", "failed")], init.McpServers);
        Assert.Null(init.Model);
        Assert.Null(init.ApiKeySource);
    }

    [Fact]
    public void TextDelta_YieldsTheText()
    {
        ClaudeStreamParser parser = new();
        Assert.Empty(parser.Parse(Fixtures.MessageStart));

        Assert.Equal([new TextDelta("pong one")], parser.Parse(Fixtures.TextDelta));
    }

    [Fact]
    public void TextOfALaterMessage_StartsANewParagraph_Once()
    {
        ClaudeStreamParser parser = new();
        List<AssistantEvent> events = [];
        foreach (string line in new[] { Fixtures.MessageStart, Fixtures.TextDelta, Fixtures.TextDelta, Fixtures.MessageStart, Fixtures.TextDelta, Fixtures.TextDelta })
        {
            events.AddRange(parser.Parse(line));
        }

        Assert.Equal(
            [new TextDelta("pong one"), new TextDelta("pong one"), new TextDelta("\n\n"), new TextDelta("pong one"), new TextDelta("pong one")],
            events);
    }

    [Fact]
    public void ALaterMessageWithoutEarlierText_GetsNoParagraphBreak()
    {
        ClaudeStreamParser parser = new();
        List<AssistantEvent> events = [];
        foreach (string line in new[] { Fixtures.MessageStart, Fixtures.ToolUseStart, Fixtures.MessageStart, Fixtures.TextDelta })
        {
            events.AddRange(parser.Parse(line));
        }

        Assert.Equal([new TextDelta("pong one")], events);
    }

    [Fact]
    public void Assistant_YieldsOneToolCallStartedPerToolUse_AndIgnoresText()
    {
        const string line = """{"type":"assistant","message":{"content":[{"type":"text","text":"Sure."},{"type":"tool_use","id":"t1","name":"mcp__worktracker__list_tasks","input":{}},{"type":"tool_use","id":"t2","name":"mcp__worktracker__get_reminders"}]}}""";

        IReadOnlyList<AssistantEvent> events = new ClaudeStreamParser().Parse(line);

        Assert.Equal([new ToolCallStarted("t1", "mcp__worktracker__list_tasks", "{}"), new ToolCallStarted("t2", "mcp__worktracker__get_reminders", "{}")], events);
    }

    [Fact]
    public void Assistant_KeepsTheRawInputJson()
    {
        ToolCallStarted started = Assert.IsType<ToolCallStarted>(Assert.Single(new ClaudeStreamParser().Parse(Fixtures.AssistantToolUse)));

        Assert.Equal("toolu_01A", started.ToolUseId);
        Assert.Equal("mcp__worktracker__create_task", started.ToolName);
        Assert.Equal("""{"title":"Probe task"}""", started.InputJson);
    }

    [Fact]
    public void User_ToolResultAsBlocks_JoinsTheTextBlocks()
    {
        Assert.Equal([new ToolCallCompleted("toolu_01A", false, """{"id": "1111"}""")], new ClaudeStreamParser().Parse(Fixtures.UserToolResultBlocks));
    }

    [Fact]
    public void User_ToolResultAsString_AndAnError()
    {
        const string line = """{"type":"user","message":{"content":[{"type":"tool_result","tool_use_id":"t1","content":"Unknown status 'x'.","is_error":true},{"type":"tool_result","tool_use_id":"t2","content":[{"type":"text","text":"a"},{"type":"image"},{"type":"text","text":"b"}]}]}}""";

        Assert.Equal(
            [new ToolCallCompleted("t1", true, "Unknown status 'x'."), new ToolCallCompleted("t2", false, "a\nb")],
            new ClaudeStreamParser().Parse(line));
    }

    [Fact]
    public void RateLimitEvent_YieldsTheUtilizations()
    {
        Assert.Equal([new RateLimitUpdated("allowed", 0.02, 0.13)], new ClaudeStreamParser().Parse(Fixtures.RateLimit));
    }

    [Fact]
    public void RateLimitEvent_WithoutWindows_YieldsNulls()
    {
        Assert.Equal([new RateLimitUpdated("allowed_warning", null, null)], new ClaudeStreamParser().Parse("""{"type":"rate_limit_event","rate_limit_info":{"status":"allowed_warning"}}"""));
    }

    [Fact]
    public void Result_OfARefusedKey_CarriesTheApiStatus()
    {
        Assert.Equal(
            [new TurnCompleted("Invalid API key · Fix external API key", true, "success", 312, 1, ApiErrorStatus: 401)],
            new ClaudeStreamParser().Parse(Fixtures.ResultRefusedKey));
    }

    [Theory]
    [InlineData("\"api_error_status\":null,")]
    [InlineData("\"api_error_status\":\"401\",")]
    [InlineData("\"api_error_status\":401.5,")]
    [InlineData("")]
    public void Result_WithoutAReadableApiStatus_HasNone(string property)
    {
        string line = "{\"type\":\"result\",\"subtype\":\"success\",\"is_error\":true," + property + "\"result\":\"x\",\"num_turns\":1,\"duration_ms\":5}";

        TurnCompleted completed = Assert.IsType<TurnCompleted>(Assert.Single(new ClaudeStreamParser().Parse(line)));

        Assert.Null(completed.ApiErrorStatus);
        Assert.True(completed.IsError);
    }

    [Fact]
    public void Result_YieldsTurnCompleted()
    {
        Assert.Equal([new TurnCompleted("done", false, "success", 1717, 2)], new ClaudeStreamParser().Parse(Fixtures.Result));
    }

    [Fact]
    public void ErrorResult_IsFlagged()
    {
        const string line = """{"type":"result","subtype":"error_during_execution","is_error":true,"result":"Something failed"}""";

        Assert.Equal([new TurnCompleted("Something failed", true, "error_during_execution", 0, 0)], new ClaudeStreamParser().Parse(line));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not json")]
    [InlineData("{\"type\":")]
    [InlineData("[1,2,3]")]
    [InlineData("42")]
    [InlineData("""{"no":"type"}""")]
    [InlineData("""{"type":"something_new","x":1}""")]
    [InlineData("""{"type":"system","subtype":"status","status":"requesting"}""")]
    [InlineData("""{"type":"stream_event","event":{"type":"content_block_start","index":0,"content_block":{"type":"tool_use","id":"toolu_01A","name":"x","input":{}}}}""")]
    [InlineData("""{"type":"stream_event","event":{"type":"content_block_delta","index":0,"delta":{"type":"input_json_delta","partial_json":"{"}}}""")]
    [InlineData("""{"type":"stream_event","event":"oops"}""")]
    [InlineData("""{"type":"assistant","message":{"content":"text"}}""")]
    [InlineData("""{"type":"user","message":null}""")]
    [InlineData("""{"type":"system","subtype":"init","session_id":42,"mcp_servers":"x"}""")]
    public void UnknownOrMalformedLines_YieldNothingOrDefaults_AndNeverThrow(string line)
    {
        IReadOnlyList<AssistantEvent> events = new ClaudeStreamParser().Parse(line);

        Assert.All(events, assistantEvent => Assert.IsType<SessionInitialized>(assistantEvent));
    }
}
