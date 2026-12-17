using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Assistant.Cli;
using Enigma.WorkTracker.Assistant.UnitTests.Fakes;
using Enigma.WorkTracker.Core;
using Enigma.WorkTracker.Core.Settings;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Enigma.WorkTracker.Assistant.UnitTests;

public sealed class ClaudeCliAssistantClientTests : IDisposable
{
    private const string Exe = @"C:\Users\me\.local\bin\claude.exe";
    private static readonly ClaudeTurnOptions Options = new("System prompt", "opus", new Guid("a2ea0000-0000-0000-0000-000000000001"), Resume: false, McpConfigPath: "mcp.json");

    private readonly AppPaths _paths = new(Path.Combine(Path.GetTempPath(), "worktracker-assistant-" + Guid.NewGuid().ToString("N")));
    private readonly FakeProcessRunner _runner = new();

    public void Dispose()
    {
        if (Directory.Exists(_paths.RootDirectory))
        {
            Directory.Delete(_paths.RootDirectory, recursive: true);
        }
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private ClaudeCliAssistantClient Create(string? executable = Exe, TimeSpan? timeout = null)
        => new(new StubLocator(executable), _runner, _paths, NullLogger<ClaudeCliAssistantClient>.Instance, timeout ?? TimeSpan.FromMinutes(10));

    private static async Task<List<AssistantEvent>> CollectAsync(IAsyncEnumerable<AssistantEvent> events)
    {
        List<AssistantEvent> list = [];
        await foreach (AssistantEvent assistantEvent in events)
        {
            list.Add(assistantEvent);
        }

        return list;
    }

    [Fact]
    public async Task Success_StreamsTheParsedEvents_AndDisposesTheProcess()
    {
        FakeProcessRunner.FakeProcess process = _runner.Enqueue(
            [Fixtures.Init, Fixtures.Status, Fixtures.MessageStart, Fixtures.TextDelta, Fixtures.AssistantToolUse, Fixtures.UserToolResultBlocks, Fixtures.RateLimit, Fixtures.Result]);

        List<AssistantEvent> events = await CollectAsync(Create().RunTurnAsync("Hello", Options, Ct));

        Assert.Collection(
            events,
            e => Assert.IsType<SessionInitialized>(e),
            e => Assert.Equal(new TextDelta("pong one"), e),
            e => Assert.IsType<ToolCallStarted>(e),
            e => Assert.IsType<ToolCallCompleted>(e),
            e => Assert.IsType<RateLimitUpdated>(e),
            e => Assert.Equal(new TurnCompleted("done", false, "success", 1717, 2), e));
        Assert.True(process.IsDisposed);
    }

    [Fact]
    public async Task NoFileAccess_KeepsTheSystemPrompt_AndCreatesNoFilesFolder()
    {
        _runner.Enqueue([Fixtures.Result]);

        await CollectAsync(Create().RunTurnAsync("Hi", Options, Ct));

        ProcessSpec spec = Assert.Single(_runner.Started);
        Assert.Equal("System prompt", spec.Arguments[spec.Arguments.ToList().IndexOf("--system-prompt") + 1]);
        Assert.DoesNotContain("--add-dir", spec.Arguments);
        Assert.False(Directory.Exists(_paths.FilesDirectory));
    }

    [Fact]
    public async Task AppDirectory_AddsTheHomeFolder_AppendsTheFileSection_AndCreatesTheFilesFolder()
    {
        _runner.Enqueue([Fixtures.Result]);

        await CollectAsync(Create().RunTurnAsync("Hi", Options with { FileAccess = AssistantFileAccess.AppDirectory }, Ct));

        ProcessSpec spec = Assert.Single(_runner.Started);
        List<string> arguments = [.. spec.Arguments];
        Assert.Equal(_paths.RootDirectory, arguments[arguments.IndexOf("--add-dir") + 1]);
        Assert.Equal(
            AssistantSystemPrompt.WithFileAccess("System prompt", AssistantFileAccess.AppDirectory, _paths.RootDirectory, _paths.FilesDirectory),
            arguments[arguments.IndexOf("--system-prompt") + 1]);
        Assert.Equal(_paths.AssistantDirectory, spec.WorkingDirectory);
        Assert.True(Directory.Exists(_paths.FilesDirectory));
    }

    [Fact]
    public async Task Unlimited_BypassesThePermissionChecks_FromTheSameWorkingDirectory()
    {
        _runner.Enqueue([Fixtures.Result]);

        await CollectAsync(Create().RunTurnAsync("Hi", Options with { FileAccess = AssistantFileAccess.Unlimited }, Ct));

        ProcessSpec spec = Assert.Single(_runner.Started);
        Assert.Contains("--dangerously-skip-permissions", spec.Arguments);
        Assert.Equal(_paths.AssistantDirectory, spec.WorkingDirectory);
        Assert.True(Directory.Exists(_paths.FilesDirectory));
    }

    [Fact]
    public async Task TheProcessSpec_CarriesTheExecutable_Arguments_WorkingDirectory_RemovedVariables_AndPrompt()
    {
        _runner.Enqueue([Fixtures.Result]);

        await CollectAsync(Create().RunTurnAsync("What is due today?", Options, Ct));

        ProcessSpec spec = Assert.Single(_runner.Started);
        Assert.Equal(Exe, spec.FileName);
        Assert.Equal(ClaudeCliArguments.Build(Options), spec.Arguments);
        Assert.Equal(_paths.AssistantDirectory, spec.WorkingDirectory);
        Assert.True(Directory.Exists(_paths.AssistantDirectory));
        Assert.Equal(
            ["ANTHROPIC_API_KEY", "ANTHROPIC_AUTH_TOKEN", "ANTHROPIC_BASE_URL", "CLAUDE_CODE_USE_BEDROCK", "CLAUDE_CODE_USE_VERTEX", "CLAUDE_CODE_USE_FOUNDRY"],
            spec.RemovedEnvironmentVariables);
        Assert.Equal("What is due today?", spec.StandardInput);
    }

    [Fact]
    public async Task ExitWithoutResult_FailsWithStderr()
    {
        _runner.Enqueue([Fixtures.Init], error: "  Error: Invalid API key · Please run /login  \n", exitCode: 1);

        List<AssistantEvent> events = await CollectAsync(Create().RunTurnAsync("Hi", Options, Ct));

        Assert.Equal(new TurnFailed("Error: Invalid API key · Please run /login"), events[^1]);
    }

    [Fact]
    public async Task ExitWithoutResultNorStderr_FailsWithTheExitCode()
    {
        _runner.Enqueue([], exitCode: 3);

        List<AssistantEvent> events = await CollectAsync(Create().RunTurnAsync("Hi", Options, Ct));

        Assert.Equal([new TurnFailed("Claude Code exited with code 3.")], events);
    }

    [Fact]
    public async Task LongStderr_IsCutAt2000Characters()
    {
        _runner.Enqueue([], error: new string('e', 5000), exitCode: 1);

        TurnFailed failed = Assert.IsType<TurnFailed>(Assert.Single(await CollectAsync(Create().RunTurnAsync("Hi", Options, Ct))));

        Assert.Equal(2000, failed.Message.Length);
    }

    [Fact]
    public async Task MissingCli_Fails_WithoutStartingAProcess()
    {
        List<AssistantEvent> events = await CollectAsync(Create(executable: null).RunTurnAsync("Hi", Options, Ct));

        Assert.Equal([new TurnFailed("Claude Code was not found. Install it, or set its path in Settings > Assistant.")], events);
        Assert.Empty(_runner.Started);
    }

    [Fact]
    public async Task Cancellation_KillsTheProcess_AndPropagates()
    {
        FakeProcessRunner.FakeProcess process = _runner.Enqueue([Fixtures.Init, Fixtures.MessageStart, Fixtures.TextDelta], hangAfterLines: true);
        using CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        List<AssistantEvent> received = [];

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            await foreach (AssistantEvent assistantEvent in Create().RunTurnAsync("Hi", Options, cancellation.Token))
            {
                received.Add(assistantEvent);
                if (assistantEvent is TextDelta)
                {
                    await cancellation.CancelAsync();
                }
            }
        });

        Assert.True(process.IsKilled);
        Assert.True(process.IsDisposed);
        Assert.Equal(2, received.Count);
    }

    [Fact]
    public async Task ATurnPastTheTimeLimit_IsKilled_AndFails()
    {
        FakeProcessRunner.FakeProcess process = _runner.Enqueue([Fixtures.Init], hangAfterLines: true);

        List<AssistantEvent> events = await CollectAsync(Create(timeout: TimeSpan.FromMilliseconds(200)).RunTurnAsync("Hi", Options, Ct));

        Assert.Equal(new TurnFailed("The assistant did not answer within 10 minutes."), events[^1]);
        Assert.True(process.IsKilled);
        Assert.True(process.IsDisposed);
    }

    [Fact]
    public async Task StoppingTheEnumerationEarly_StillDisposesTheProcess()
    {
        FakeProcessRunner.FakeProcess process = _runner.Enqueue([Fixtures.Init, Fixtures.Result]);

        await foreach (AssistantEvent assistantEvent in Create().RunTurnAsync("Hi", Options, Ct))
        {
            break;
        }

        Assert.True(process.IsKilled);
        Assert.True(process.IsDisposed);
    }

    private sealed class StubLocator(string? executable) : IClaudeCliLocator
    {
        public string? Locate() => executable;
    }
}
