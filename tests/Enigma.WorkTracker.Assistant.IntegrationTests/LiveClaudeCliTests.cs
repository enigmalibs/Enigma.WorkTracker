using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Assistant.Cli;
using Enigma.WorkTracker.Assistant.Mcp;
using Enigma.WorkTracker.Assistant.UnitTests.Fakes;
using Enigma.WorkTracker.Core;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Settings;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Enigma.WorkTracker.Assistant.IntegrationTests;

/// <summary>
/// Real turns against the installed Claude Code. With <c>WORKTRACKER_TEST_CLAUDE=1</c>: the turns signed in
/// with the Claude subscription (they count against it), and one with a key Anthropic refuses (it costs
/// nothing). With <c>WORKTRACKER_TEST_CLAUDE_API_KEY</c> set to an Anthropic API key: one turn billed to it.
/// </summary>
public sealed class LiveClaudeCliTests
{
    private const string SubscriptionSkipReason = "Set WORKTRACKER_TEST_CLAUDE=1 to run a real Claude Code turn.";

    private static bool RunsLiveTurns => Environment.GetEnvironmentVariable("WORKTRACKER_TEST_CLAUDE") == "1";

    private static AssistantSettings Subscription(AssistantFileAccess fileAccess = AssistantFileAccess.None)
        => new() { Model = "haiku", FileAccess = fileAccess, Authentication = AssistantAuthentication.Subscription };

    // The production wiring, with the real process runner: the sign-in is read from the settings.
    private static ClaudeCliAssistantClient CreateClient(FakeAppSettingsStore settings, IAppPaths paths)
        => new(
            new ClaudeCliLauncher(new ClaudeCliLocator(settings), new SystemProcessRunner(), paths, new AssistantSignInService(settings, new PlainSecretProtector())),
            paths,
            NullLogger<ClaudeCliAssistantClient>.Instance);

    private static async Task<List<AssistantEvent>> SendWithKeyAsync(string apiKey, CancellationToken ct)
    {
        await using WorkTrackerServices services = await WorkTrackerServices.CreateAsync();
        FakeAppSettingsStore settings = new(new AppSettings { Assistant = new AssistantSettings { Model = "haiku" } });
        Assert.Equal(AssistantAuthentication.ApiKey, settings.Current.Assistant.Authentication);
        await new AssistantSignInService(settings, new PlainSecretProtector()).SaveApiKeyAsync(apiKey, ct);
        AssistantConversation conversation = new(CreateClient(settings, services.Paths), new NoEndpoint(), settings, TimeProvider.System);

        List<AssistantEvent> events = [];
        await foreach (AssistantEvent assistantEvent in conversation.SendAsync("Reply with the single word pong.", cancellationToken: ct))
        {
            events.Add(assistantEvent);
        }

        return events;
    }

    [Fact]
    public async Task ARealTurn_WithAnApiKey_IsBilledToTheKey()
    {
        string? apiKey = Environment.GetEnvironmentVariable("WORKTRACKER_TEST_CLAUDE_API_KEY");
        Assert.SkipWhen(string.IsNullOrWhiteSpace(apiKey), "Set WORKTRACKER_TEST_CLAUDE_API_KEY to an Anthropic API key to run a real Claude Code turn billed to it.");

        List<AssistantEvent> events = await SendWithKeyAsync(apiKey!, TestContext.Current.CancellationToken);

        Assert.DoesNotContain(events, assistantEvent => assistantEvent is TurnFailed);
        Assert.Equal("ANTHROPIC_API_KEY", Assert.Single(events.OfType<SessionInitialized>()).ApiKeySource);
        TurnCompleted completed = Assert.Single(events.OfType<TurnCompleted>());
        Assert.False(completed.IsError);
        Assert.Contains("pong", completed.ResultText, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ARealTurn_WithARefusedKey_UsesTheKey_NotTheStoredLogin()
    {
        Assert.SkipUnless(RunsLiveTurns, SubscriptionSkipReason);

        // Not a key: Anthropic refuses it, so nothing is billed. Were the stored subscription login used
        // instead, the turn would succeed and "apiKeySource" would read "none".
        List<AssistantEvent> events = await SendWithKeyAsync("sk-ant-api03-not-a-real-key", TestContext.Current.CancellationToken);

        Assert.Equal("ANTHROPIC_API_KEY", Assert.Single(events.OfType<SessionInitialized>()).ApiKeySource);
        TurnCompleted completed = Assert.Single(events.OfType<TurnCompleted>());
        Assert.True(completed.IsError);
        Assert.Equal(401, completed.ApiErrorStatus);
        Assert.Equal(ClaudeCliAssistantClient.RefusedApiKeyMessage, completed.ResultText);
        Assert.DoesNotContain(events, assistantEvent => assistantEvent is TurnFailed);
    }

    [Fact]
    public async Task ARealTurn_ReachesTheServer_AndCallsATool()
    {
        Assert.SkipUnless(RunsLiveTurns, SubscriptionSkipReason);
        CancellationToken ct = TestContext.Current.CancellationToken;

        await using WorkTrackerServices services = await WorkTrackerServices.CreateAsync();
        await services.Projects.CreateAsync(new ProjectDraft { Name = "Work" }, ct);
        await services.Projects.CreateAsync(new ProjectDraft { Name = "Home" }, ct);
        await using WorkTrackerMcpServer server = new(services.Toolset, services.Paths, NullLoggerFactory.Instance);
        await server.StartAsync(ct);
        Assert.NotNull(server.McpConfigPath);

        FakeAppSettingsStore settings = new(new AppSettings { Assistant = Subscription() });
        ClaudeCliAssistantClient client = CreateClient(settings, services.Paths);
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
        Assert.SkipUnless(RunsLiveTurns, SubscriptionSkipReason);
        CancellationToken ct = TestContext.Current.CancellationToken;

        await using WorkTrackerServices services = await WorkTrackerServices.CreateAsync();
        FakeAppSettingsStore settings = new(new AppSettings { Assistant = Subscription(AssistantFileAccess.AppDirectory) });
        ClaudeCliAssistantClient client = CreateClient(settings, services.Paths);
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
        Assert.SkipUnless(RunsLiveTurns, SubscriptionSkipReason);
        CancellationToken ct = TestContext.Current.CancellationToken;

        await using WorkTrackerServices services = await WorkTrackerServices.CreateAsync();
        await using WorkTrackerMcpServer server = new(services.Toolset, services.Paths, NullLoggerFactory.Instance);
        await server.StartAsync(ct);
        FakeAppSettingsStore settings = new(new AppSettings { Assistant = Subscription() });
        ClaudeCliAssistantClient client = CreateClient(settings, services.Paths);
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
