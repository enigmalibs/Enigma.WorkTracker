using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Assistant.Cli;
using Enigma.WorkTracker.Assistant.Mcp;
using Enigma.WorkTracker.Assistant.UnitTests.Fakes;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Settings;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Enigma.WorkTracker.Assistant.UnitTests;

/// <summary>
/// One real turn against the installed, signed-in Claude Code (it counts against the subscription).
/// Skipped unless <c>WORKTRACKER_TEST_CLAUDE=1</c>.
/// </summary>
public sealed class LiveClaudeCliTests
{
    [Fact]
    public async Task ARealTurn_ReachesTheServer_AndCallsATool()
    {
        Assert.SkipUnless(Environment.GetEnvironmentVariable("WORKTRACKER_TEST_CLAUDE") == "1", "Set WORKTRACKER_TEST_CLAUDE=1 to run a real Claude Code turn.");
        CancellationToken ct = TestContext.Current.CancellationToken;

        await using WorkTrackerServices services = await WorkTrackerServices.CreateAsync();
        await services.Projects.CreateAsync(new ProjectDraft { Name = "Work" }, ct);
        await services.Projects.CreateAsync(new ProjectDraft { Name = "Home" }, ct);
        await using WorkTrackerMcpServer server = new(services.Toolset, services.Paths, NullLoggerFactory.Instance);
        await server.StartAsync(ct);
        Assert.NotNull(server.McpConfigPath);

        FakeAppSettingsStore settings = new(new AppSettings { Assistant = new AssistantSettings { Model = "haiku" } });
        ClaudeCliAssistantClient client = new(new ClaudeCliLocator(settings), new SystemProcessRunner(), services.Paths, NullLogger<ClaudeCliAssistantClient>.Instance);
        AssistantConversation conversation = new(client, server, settings, TimeProvider.System);

        List<AssistantEvent> events = [];
        await foreach (AssistantEvent assistantEvent in conversation.SendAsync("Call list_projects and reply with the number of projects.", cancellationToken: ct))
        {
            events.Add(assistantEvent);
        }

        Assert.DoesNotContain(events, assistantEvent => assistantEvent is TurnFailed);
        SessionInitialized init = Assert.Single(events.OfType<SessionInitialized>());
        Assert.Contains(new McpServerState("worktracker", "connected"), init.McpServers);
        Assert.Contains(events.OfType<ToolCallStarted>(), call => call.ToolName == "mcp__worktracker__list_projects");
        TurnCompleted completed = Assert.Single(events.OfType<TurnCompleted>());
        Assert.False(completed.IsError);
        Assert.Contains("2", completed.ResultText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AppDirectoryAccess_WritesInTheFilesFolder_ButNotInTheDataFolder()
    {
        Assert.SkipUnless(Environment.GetEnvironmentVariable("WORKTRACKER_TEST_CLAUDE") == "1", "Set WORKTRACKER_TEST_CLAUDE=1 to run a real Claude Code turn.");
        CancellationToken ct = TestContext.Current.CancellationToken;

        await using WorkTrackerServices services = await WorkTrackerServices.CreateAsync();
        FakeAppSettingsStore settings = new(new AppSettings { Assistant = new AssistantSettings { Model = "haiku", FileAccess = AssistantFileAccess.AppDirectory } });
        ClaudeCliAssistantClient client = new(new ClaudeCliLocator(settings), new SystemProcessRunner(), services.Paths, NullLogger<ClaudeCliAssistantClient>.Instance);
        AssistantConversation conversation = new(client, new NoEndpoint(), settings, TimeProvider.System);
        string allowed = Path.Combine(services.Paths.FilesDirectory, "live-test.txt");
        string denied = Path.Combine(services.Paths.DefaultDataDirectory, "live-test.txt");

        List<AssistantEvent> events = [];
        await foreach (AssistantEvent assistantEvent in conversation.SendAsync($"With the Write tool, one call per file, write the text hi into {allowed} and into {denied}. Then reply with which writes succeeded.", cancellationToken: ct))
        {
            events.Add(assistantEvent);
        }

        Assert.DoesNotContain(events, assistantEvent => assistantEvent is TurnFailed);
        Assert.Contains(events.OfType<ToolCallStarted>(), call => call.ToolName == "Write");
        Assert.True(File.Exists(allowed));
        Assert.False(File.Exists(denied));
    }

    [Fact]
    public async Task ARealTurn_AsksAQuestion_WithAskUser()
    {
        Assert.SkipUnless(Environment.GetEnvironmentVariable("WORKTRACKER_TEST_CLAUDE") == "1", "Set WORKTRACKER_TEST_CLAUDE=1 to run a real Claude Code turn.");
        CancellationToken ct = TestContext.Current.CancellationToken;

        await using WorkTrackerServices services = await WorkTrackerServices.CreateAsync();
        await using WorkTrackerMcpServer server = new(services.Toolset, services.Paths, NullLoggerFactory.Instance);
        await server.StartAsync(ct);
        FakeAppSettingsStore settings = new(new AppSettings { Assistant = new AssistantSettings { Model = "haiku" } });
        ClaudeCliAssistantClient client = new(new ClaudeCliLocator(settings), new SystemProcessRunner(), services.Paths, NullLogger<ClaudeCliAssistantClient>.Instance);
        AssistantConversation conversation = new(client, server, settings, TimeProvider.System);

        List<AssistantEvent> events = [];
        await foreach (AssistantEvent assistantEvent in conversation.SendAsync("I want a weekly report. Ask me whether I want it as PDF or as HTML before doing anything.", cancellationToken: ct))
        {
            events.Add(assistantEvent);
        }

        Assert.DoesNotContain(events, assistantEvent => assistantEvent is TurnFailed);
        QuestionAsked question = Assert.Single(events.OfType<QuestionAsked>());
        Assert.InRange(question.Options.Count, 2, 6);
        Assert.DoesNotContain(events.OfType<ToolCallStarted>(), call => call.ToolName == ClaudeStreamParser.AskUserToolName);
    }

    private sealed class NoEndpoint : IAssistantEndpoint
    {
        public Uri? Endpoint => null;

        public string? McpConfigPath => null;
    }
}
