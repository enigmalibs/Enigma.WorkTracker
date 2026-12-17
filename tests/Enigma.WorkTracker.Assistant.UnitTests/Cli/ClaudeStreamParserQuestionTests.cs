using System.Collections.Generic;
using System.Linq;
using Enigma.WorkTracker.Assistant.Cli;
using Xunit;

namespace Enigma.WorkTracker.Assistant.UnitTests.Cli;

public sealed class ClaudeStreamParserQuestionTests
{
    private const string AskUser = """{"type":"assistant","message":{"role":"assistant","content":[{"type":"tool_use","id":"toolu_Q1","name":"mcp__worktracker__ask_user","input":{"question":" Which task? ","options":[{"label":"Write the report","description":"Due Friday"},{"label":" Call the client "}],"multiSelect":false}}]}}""";
    private const string AskUserMulti = """{"type":"assistant","message":{"role":"assistant","content":[{"type":"tool_use","id":"toolu_Q2","name":"mcp__worktracker__ask_user","input":{"question":"Which ones?","options":["A","B","C"],"multiSelect":true}}]}}""";
    private const string AskUserOneOption = """{"type":"assistant","message":{"role":"assistant","content":[{"type":"tool_use","id":"toolu_Q3","name":"mcp__worktracker__ask_user","input":{"question":"Sure?","options":[{"label":"Yes"}]}}]}}""";
    private const string Asked = """{"type":"user","message":{"role":"user","content":[{"tool_use_id":"toolu_Q1","type":"tool_result","content":[{"type":"text","text":"The question is on screen."}]}]}}""";
    private const string AskedMulti = """{"type":"user","message":{"role":"user","content":[{"tool_use_id":"toolu_Q2","type":"tool_result","content":"The question is on screen."}]}}""";
    private const string AskedOneOption = """{"type":"user","message":{"role":"user","content":[{"tool_use_id":"toolu_Q3","type":"tool_result","content":"ok"}]}}""";
    private const string Refused = """{"type":"user","message":{"role":"user","content":[{"tool_use_id":"toolu_Q1","type":"tool_result","is_error":true,"content":"Give 2 to 6 options."}]}}""";

    [Fact]
    public void AnAcceptedQuestion_YieldsQuestionAsked_OnItsResult_AndNoToolActivity()
    {
        ClaudeStreamParser parser = new();

        Assert.Empty(parser.Parse(AskUser));
        QuestionAsked question = Assert.IsType<QuestionAsked>(Assert.Single(parser.Parse(Asked)));

        Assert.Equal("toolu_Q1", question.ToolUseId);
        Assert.Equal("Which task?", question.Question);
        Assert.Equal([new QuestionOption("Write the report", "Due Friday"), new QuestionOption("Call the client", null)], question.Options);
        Assert.False(question.MultiSelect);
    }

    [Fact]
    public void MultiSelect_AndPlainStringOptions_AreRead()
    {
        ClaudeStreamParser parser = new();
        parser.Parse(AskUserMulti);

        QuestionAsked question = Assert.IsType<QuestionAsked>(Assert.Single(parser.Parse(AskedMulti)));

        Assert.True(question.MultiSelect);
        Assert.Equal(["A", "B", "C"], question.Options.Select(option => option.Label));
    }

    [Fact]
    public void ARefusedQuestion_YieldsNothing()
    {
        ClaudeStreamParser parser = new();
        parser.Parse(AskUser);

        Assert.Empty(parser.Parse(Refused));
    }

    [Fact]
    public void AQuestionThatCannotBeShown_YieldsNothing_EvenIfAccepted()
    {
        ClaudeStreamParser parser = new();
        parser.Parse(AskUserOneOption);

        Assert.Empty(parser.Parse(AskedOneOption));
    }

    [Fact]
    public void OtherTools_StillYieldTheirActivity()
    {
        ClaudeStreamParser parser = new();

        Assert.IsType<ToolCallStarted>(Assert.Single(parser.Parse(Fixtures.AssistantToolUse)));
        Assert.IsType<ToolCallCompleted>(Assert.Single(parser.Parse(Fixtures.UserToolResultBlocks)));
    }

    [Fact]
    public void AResultOfAnUnknownCall_IsAPlainToolCompletion()
    {
        IReadOnlyList<AssistantEvent> events = new ClaudeStreamParser().Parse(Asked);

        Assert.Equal([new ToolCallCompleted("toolu_Q1", false, "The question is on screen.")], events);
    }
}
