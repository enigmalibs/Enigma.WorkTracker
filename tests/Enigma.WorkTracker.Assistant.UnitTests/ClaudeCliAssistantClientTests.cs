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
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Enigma.WorkTracker.Assistant.UnitTests;

public sealed class ClaudeCliAssistantClientTests : IDisposable
{
    private const string Exe = @"C:\Users\me\.local\bin\claude.exe";
    private const string Key = "sk-ant-api03-test-key";
    private static readonly ClaudeTurnOptions Options = new("System prompt", "opus", new Guid("a2ea0000-0000-0000-0000-000000000001"), Resume: false, McpConfigPath: "mcp.json");

    private readonly AppPaths _paths = new(Path.Combine(Path.GetTempPath(), "worktracker-assistant-" + Guid.NewGuid().ToString("N")));
    private readonly FakeProcessRunner _runner = new();
    private readonly RecordingLoggerFactory _logs = new();

    public void Dispose()
    {
        _logs.Dispose();
        if (Directory.Exists(_paths.RootDirectory))
        {
            Directory.Delete(_paths.RootDirectory, recursive: true);
        }
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // Signed in with the subscription unless the test says otherwise: what every turn was before the API key.
    private ClaudeCliAssistantClient Create(string? executable = Exe, TimeSpan? timeout = null, AssistantSignIn? signIn = null)
        => new(
            new ClaudeCliLauncher(new StubClaudeCliLocator(executable), _runner, _paths, new StubSignInService(signIn)),
            _paths,
            _logs.CreateLogger<ClaudeCliAssistantClient>(),
            timeout ?? TimeSpan.FromMinutes(10));

    private IReadOnlyList<string> Warnings => _logs.Messages(LogLevel.Warning, typeof(ClaudeCliAssistantClient).FullName!);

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
    public async Task ALineThatCannotBeRead_IsLoggedByItsLengthOnly_AndTheTurnGoesOn()
    {
        const string unreadable = """{"type":"assistant","text":"my secret plan""";
        _runner.Enqueue([Fixtures.Init, unreadable, "", """{"type":"something_new"}""", Fixtures.Result]);

        List<AssistantEvent> events = await CollectAsync(Create().RunTurnAsync("Hello", Options, Ct));

        Assert.IsType<TurnCompleted>(events[^1]);
        string client = typeof(ClaudeCliAssistantClient).FullName!;
        string skipped = Assert.Single(_logs.Messages(LogLevel.Debug, client));
        Assert.Contains($" {unreadable.Length} characters", skipped, StringComparison.Ordinal);
        Assert.Contains(_logs.Messages(LogLevel.Information, client), message => message.Contains("unreadable lines: 1", StringComparison.Ordinal));
        Assert.All(Enum.GetValues<LogLevel>().SelectMany(level => _logs.Messages(level, client)), message => Assert.DoesNotContain("secret", message, StringComparison.Ordinal));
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
        Assert.Empty(spec.EnvironmentVariables);
        Assert.Equal("What is due today?", spec.StandardInput);
    }

    [Fact]
    public async Task AnApiKey_ReachesTheProcessThroughItsEnvironment_AndNothingElse()
    {
        _runner.Enqueue([Fixtures.InitWithApiKey, Fixtures.Result]);

        List<AssistantEvent> events = await CollectAsync(Create(signIn: StubSignInService.WithKey(Key)).RunTurnAsync("What is due today?", Options, Ct));

        ProcessSpec spec = Assert.Single(_runner.Started);
        Assert.Equal([new("ANTHROPIC_API_KEY", Key)], spec.EnvironmentVariables);
        Assert.Contains("ANTHROPIC_API_KEY", spec.RemovedEnvironmentVariables);
        Assert.Equal(ClaudeCliArguments.Build(Options), spec.Arguments);
        Assert.DoesNotContain(spec.Arguments, argument => argument.Contains(Key, StringComparison.Ordinal));
        Assert.Equal("What is due today?", spec.StandardInput);
        Assert.DoesNotContain(events, assistantEvent => assistantEvent is TurnFailed);
        Assert.DoesNotContain(_logs.Messages(LogLevel.Information, typeof(ClaudeCliAssistantClient).FullName!), message => message.Contains(Key, StringComparison.Ordinal));
    }

    [Fact]
    public async Task AnApiKeySignIn_WithoutAKey_Fails_WithoutStartingAProcess()
    {
        List<AssistantEvent> events = await CollectAsync(Create(signIn: StubSignInService.WithoutKey).RunTurnAsync("Hi", Options with { FileAccess = AssistantFileAccess.AppDirectory }, Ct));

        Assert.Equal(
            [new TurnFailed("No API key is saved. Enter your Anthropic API key in Settings > Assistant sign-in, or choose your Claude subscription there.")],
            events);
        Assert.Empty(_runner.Started);
        Assert.False(Directory.Exists(_paths.FilesDirectory));
    }

    [Fact]
    public async Task MissingCli_IsSaidBeforeAMissingKey()
    {
        List<AssistantEvent> events = await CollectAsync(Create(executable: null, signIn: StubSignInService.WithoutKey).RunTurnAsync("Hi", Options, Ct));

        Assert.Equal([new TurnFailed(ClaudeCliAssistantClient.NotFoundMessage)], events);
    }

    [Fact]
    public async Task ATurnSignedInAsChosen_LogsNoWarning()
    {
        _runner.Enqueue([Fixtures.Init, Fixtures.Result]);
        _runner.Enqueue([Fixtures.InitWithApiKey, Fixtures.Result]);

        await CollectAsync(Create().RunTurnAsync("Hi", Options, Ct));
        await CollectAsync(Create(signIn: StubSignInService.WithKey(Key)).RunTurnAsync("Hi", Options, Ct));

        Assert.Empty(Warnings);
        Assert.Equal(
            [
                "Assistant turn starting with file access None, signed in with Subscription.",
                "Assistant turn starting with file access None, signed in with ApiKey.",
            ],
            _logs.Messages(LogLevel.Information, typeof(ClaudeCliAssistantClient).FullName!).Where(message => message.StartsWith("Assistant turn starting", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task ASubscriptionTurn_ThatUsedAKey_IsLoggedAsAWarning()
    {
        _runner.Enqueue([Fixtures.InitWithApiKey, Fixtures.Result]);

        await CollectAsync(Create().RunTurnAsync("Hi", Options, Ct));

        Assert.Equal(
            ["Claude Code did not sign in as chosen in the settings for this turn (chosen: Subscription, apiKeySource: ANTHROPIC_API_KEY)."],
            Warnings);
    }

    [Fact]
    public async Task AnApiKeyTurn_ThatUsedClaudeCodesOwnLogin_IsLoggedAsAWarning_WithoutTheKey()
    {
        _runner.Enqueue([Fixtures.Init, Fixtures.Result]);

        await CollectAsync(Create(signIn: StubSignInService.WithKey(Key)).RunTurnAsync("Hi", Options, Ct));

        Assert.Equal(
            ["Claude Code did not sign in as chosen in the settings for this turn (chosen: ApiKey, apiKeySource: none)."],
            Warnings);
    }

    [Fact]
    public async Task AKeyAnthropicRefuses_IsSaidInWordsThatNameSettings()
    {
        _runner.Enqueue([Fixtures.InitWithApiKey, Fixtures.ResultRefusedKey], exitCode: 1);

        List<AssistantEvent> events = await CollectAsync(Create(signIn: StubSignInService.WithKey(Key)).RunTurnAsync("Hi", Options, Ct));

        Assert.Equal(
            new TurnCompleted("Anthropic refused the API key. Check it in Settings > Assistant sign-in, or choose your Claude subscription there.", true, "success", 312, 1, 401),
            events[^1]);
        Assert.DoesNotContain(events, assistantEvent => assistantEvent is TurnFailed);
        Assert.Equal(["Anthropic refused the saved API key for this turn (HTTP 401)."], Warnings);
    }

    [Fact]
    public async Task A401_UnderTheSubscription_KeepsClaudeCodesOwnText()
    {
        _runner.Enqueue([Fixtures.Init, Fixtures.ResultRefusedKey], exitCode: 1);

        List<AssistantEvent> events = await CollectAsync(Create().RunTurnAsync("Hi", Options, Ct));

        Assert.Equal(new TurnCompleted("Invalid API key · Fix external API key", true, "success", 312, 1, 401), events[^1]);
        Assert.Empty(Warnings);
    }

    [Theory]
    [InlineData("\"is_error\":true,\"api_error_status\":429,")]
    [InlineData("\"is_error\":true,\"api_error_status\":500,")]
    [InlineData("\"is_error\":true,")]
    [InlineData("\"is_error\":false,\"api_error_status\":401,")]
    public async Task AnyOtherResult_UnderAnApiKey_IsLeftAsItIs(string properties)
    {
        string result = "{\"type\":\"result\",\"subtype\":\"success\"," + properties + "\"result\":\"As Claude Code said it\",\"num_turns\":1,\"duration_ms\":5}";
        _runner.Enqueue([Fixtures.InitWithApiKey, result]);

        List<AssistantEvent> events = await CollectAsync(Create(signIn: StubSignInService.WithKey(Key)).RunTurnAsync("Hi", Options, Ct));

        Assert.Equal("As Claude Code said it", Assert.IsType<TurnCompleted>(events[^1]).ResultText);
        Assert.Empty(Warnings);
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
}
