using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Assistant.Cli;
using Enigma.WorkTracker.Assistant.UnitTests.Fakes;
using Enigma.WorkTracker.Core;
using Enigma.WorkTracker.Core.Settings;
using Xunit;

namespace Enigma.WorkTracker.Assistant.UnitTests.Cli;

public sealed class ClaudeCliStatusServiceTests : IDisposable
{
    private const string Exe = @"C:\Users\me\.local\bin\claude.exe";
    private const string Key = "sk-ant-api03-test-key";

    // The shape of `claude auth status` on the build machine, with placeholder identity fields that must be ignored.
    private const string SignedIn = """
        {
          "loggedIn": true,
          "authMethod": "claude.ai",
          "apiProvider": "firstParty",
          "email": "someone@example.com",
          "orgId": "00000000-0000-0000-0000-000000000000",
          "orgName": "Example",
          "subscriptionType": "team"
        }
        """;

    private readonly AppPaths _paths = new(Path.Combine(Path.GetTempPath(), "worktracker-status-" + Guid.NewGuid().ToString("N")));
    private readonly FakeProcessRunner _runner = new();

    public void Dispose()
    {
        if (Directory.Exists(_paths.RootDirectory))
        {
            Directory.Delete(_paths.RootDirectory, recursive: true);
        }
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // Checked for the subscription unless the test says otherwise: the only check there was before the API key.
    private ClaudeCliStatusService Create(string? executable = Exe, TimeSpan? timeout = null, AssistantSignIn? signIn = null)
        => new(new ClaudeCliLauncher(new StubClaudeCliLocator(executable), _runner, _paths, new StubSignInService(signIn)), timeout ?? TimeSpan.FromSeconds(15));

    [Fact]
    public async Task NotInstalled_RunsNothing()
    {
        ClaudeCliStatus status = await Create(executable: null).GetStatusAsync(Ct);

        Assert.Equal(new ClaudeCliStatus(false, null, null, AssistantAuthentication.Subscription, false, null, null, null, null), status);
        Assert.False(status.IsReady);
        Assert.Empty(_runner.Started);
    }

    [Fact]
    public async Task SignedIn_ReadsTheVersionAndTheThreeAuthFields()
    {
        _runner.Enqueue(["2.1.346 (Claude Code)"]);
        _runner.Enqueue(SignedIn.Split('\n'));

        ClaudeCliStatus status = await Create().GetStatusAsync(Ct);

        Assert.Equal(new ClaudeCliStatus(true, Exe, "2.1.346", AssistantAuthentication.Subscription, true, "claude.ai", "team", null, null), status);
        Assert.True(status.IsReady);
        Assert.DoesNotContain("example", status.ToString(), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(["--version"], _runner.Started[0].Arguments);
        Assert.Equal(["auth", "status"], _runner.Started[1].Arguments);
        Assert.All(_runner.Started, spec => Assert.Equal(_paths.AssistantDirectory, spec.WorkingDirectory));
        Assert.All(_runner.Started, spec => Assert.Contains("ANTHROPIC_API_KEY", spec.RemovedEnvironmentVariables));
        Assert.All(_runner.Started, spec => Assert.Empty(spec.EnvironmentVariables));
        Assert.All(_runner.Processes, process => Assert.True(process.IsDisposed));
    }

    [Fact]
    public async Task SignedOut_IsReported()
    {
        _runner.Enqueue(["2.1.346 (Claude Code)"]);
        _runner.Enqueue(["""{ "loggedIn": false, "authMethod": "none", "apiProvider": "firstParty" }"""], exitCode: 1);

        ClaudeCliStatus status = await Create().GetStatusAsync(Ct);

        Assert.Equal(new ClaudeCliStatus(true, Exe, "2.1.346", AssistantAuthentication.Subscription, false, "none", null, null, null), status);
        Assert.False(status.IsReady);
    }

    [Fact]
    public async Task AnApiKey_IsReady_AndOnlyTheVersionIsAsked_WithoutTheKey()
    {
        _runner.Enqueue(["2.1.358 (Claude Code)"]);

        ClaudeCliStatus status = await Create(signIn: StubSignInService.WithKey(Key)).GetStatusAsync(Ct);

        Assert.Equal(new ClaudeCliStatus(true, Exe, "2.1.358", AssistantAuthentication.ApiKey, true, "api_key", null, null, null), status);
        Assert.True(status.IsReady);
        ProcessSpec spec = Assert.Single(_runner.Started);
        Assert.Equal(["--version"], spec.Arguments);
        Assert.Empty(spec.EnvironmentVariables);
        Assert.Contains("ANTHROPIC_API_KEY", spec.RemovedEnvironmentVariables);
        Assert.DoesNotContain(Key, status.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task AnApiKeySignIn_WithoutAKey_IsNotSignedIn_AndSaysWhy()
    {
        _runner.Enqueue(["2.1.358 (Claude Code)"]);

        ClaudeCliStatus status = await Create(signIn: StubSignInService.WithoutKey).GetStatusAsync(Ct);

        Assert.Equal(
            new ClaudeCliStatus(true, Exe, "2.1.358", AssistantAuthentication.ApiKey, false, null, null, AssistantSignInService.NoApiKeyMessage, null),
            status);
        Assert.False(status.IsReady);
        Assert.Single(_runner.Started);
    }

    [Fact]
    public async Task NotInstalled_StillSaysWhatTheSignInLacks()
    {
        ClaudeCliStatus status = await Create(executable: null, signIn: StubSignInService.WithoutKey).GetStatusAsync(Ct);

        Assert.Equal(new ClaudeCliStatus(false, null, null, AssistantAuthentication.ApiKey, false, null, null, AssistantSignInService.NoApiKeyMessage, null), status);
        Assert.Empty(_runner.Started);
    }

    [Fact]
    public async Task AnApiKey_WithAVersionThatCannotBeRead_KeepsTheProblem()
    {
        _runner.Enqueue([]);

        ClaudeCliStatus status = await Create(signIn: StubSignInService.WithKey(Key)).GetStatusAsync(Ct);

        Assert.Equal("Claude Code did not report its version.", status.Problem);
        Assert.True(status.IsLoggedIn);
    }

    [Theory]
    [InlineData(AssistantAuthentication.Subscription, true, true, "claude.ai", true)]
    [InlineData(AssistantAuthentication.ApiKey, true, true, "api_key", true)]
    [InlineData(AssistantAuthentication.Subscription, true, true, "api_key", false)]   // Claude Code is signed in with something else
    [InlineData(AssistantAuthentication.Subscription, true, true, "oauth_token", false)]
    [InlineData(AssistantAuthentication.ApiKey, true, true, "claude.ai", false)]
    [InlineData(AssistantAuthentication.Subscription, true, false, "claude.ai", false)]
    [InlineData(AssistantAuthentication.ApiKey, true, false, null, false)]
    [InlineData(AssistantAuthentication.Subscription, false, true, "claude.ai", false)]
    public void IsReady_NeedsTheSignInThatWasChosen(AssistantAuthentication authentication, bool installed, bool loggedIn, string? authMethod, bool ready)
    {
        ClaudeCliStatus status = new(installed, Exe, "2.1.358", authentication, loggedIn, authMethod, null, null, null);

        Assert.Equal(ready, status.IsReady);
    }

    [Theory]
    [InlineData("Not logged in. Run claude to log in.")]
    [InlineData("{ not json")]
    [InlineData("""{ "authMethod": "claude.ai" }""")]
    [InlineData("")]
    public async Task UnreadableAuthOutput_IsAProblem(string output)
    {
        _runner.Enqueue(["2.1.346 (Claude Code)"]);
        _runner.Enqueue([output]);

        ClaudeCliStatus status = await Create().GetStatusAsync(Ct);

        Assert.True(status.IsInstalled);
        Assert.False(status.IsLoggedIn);
        Assert.Equal("2.1.346", status.Version);
        Assert.Equal("The sign-in status of Claude Code could not be read.", status.Problem);
    }

    [Fact]
    public async Task NoVersionOutput_IsAProblem()
    {
        _runner.Enqueue([]);
        _runner.Enqueue(SignedIn.Split('\n'));

        ClaudeCliStatus status = await Create().GetStatusAsync(Ct);

        Assert.Null(status.Version);
        Assert.True(status.IsLoggedIn);
        Assert.Equal("Claude Code did not report its version.", status.Problem);
    }

    [Fact]
    public async Task ACommandThatHangs_IsKilledAfterTheTimeout()
    {
        FakeProcessRunner.FakeProcess version = _runner.Enqueue([], hangAfterLines: true);
        _runner.Enqueue(SignedIn.Split('\n'));

        ClaudeCliStatus status = await Create(timeout: TimeSpan.FromMilliseconds(200)).GetStatusAsync(Ct);

        Assert.True(version.IsKilled);
        Assert.True(version.IsDisposed);
        Assert.Equal("Claude Code did not answer \"--version\" within 0 seconds.", status.Problem);
        Assert.True(status.IsLoggedIn);
    }

    [Fact]
    public async Task AnExecutableThatCannotStart_IsAProblem()
    {
        ClaudeCliLauncher launcher = new(new StubClaudeCliLocator(Exe), new ThrowingRunner(), _paths, new StubSignInService());

        ClaudeCliStatus status = await new ClaudeCliStatusService(launcher).GetStatusAsync(Ct);

        Assert.True(status.IsInstalled);
        Assert.False(status.IsLoggedIn);
        Assert.StartsWith("Claude Code could not be started: ", status.Problem, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Cancellation_Propagates()
    {
        _runner.Enqueue([], hangAfterLines: true);
        using CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        cancellation.CancelAfter(100);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Create().GetStatusAsync(cancellation.Token));
    }

    private sealed class ThrowingRunner : IProcessRunner
    {
        public IRunningProcess Start(ProcessSpec spec) => throw new System.ComponentModel.Win32Exception(193, "Not a valid application.");
    }
}
