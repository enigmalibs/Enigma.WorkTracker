using System;
using System.IO;
using Enigma.WorkTracker.Assistant.Cli;
using Enigma.WorkTracker.Assistant.UnitTests.Fakes;
using Enigma.WorkTracker.Core;
using Xunit;

namespace Enigma.WorkTracker.Assistant.UnitTests.Cli;

public sealed class ClaudeCliLauncherTests : IDisposable
{
    private const string Exe = @"C:\Users\me\.local\bin\claude.exe";
    private const string Key = "sk-ant-api03-test-key";

    private readonly AppPaths _paths = new(Path.Combine(Path.GetTempPath(), "worktracker-launcher-" + Guid.NewGuid().ToString("N")));
    private readonly FakeProcessRunner _runner = new();
    private readonly StubSignInService _signIn = new();

    public void Dispose()
    {
        if (Directory.Exists(_paths.RootDirectory))
        {
            Directory.Delete(_paths.RootDirectory, recursive: true);
        }
    }

    private ClaudeCliLauncher Create(string? executable = Exe) => new(new StubClaudeCliLocator(executable), _runner, _paths, _signIn);

    [Fact]
    public void Resolve_GivesTheLocatedExecutable_AndTheSignIn()
    {
        _signIn.Current = StubSignInService.WithKey(Key);

        Assert.Equal(new ClaudeCliTarget(Exe, StubSignInService.WithKey(Key)), Create().Resolve());
        Assert.Empty(_runner.Started);
    }

    [Fact]
    public void Resolve_ReadsTheSignIn_EachTime()
    {
        ClaudeCliLauncher launcher = Create();
        ClaudeCliTarget before = launcher.Resolve();

        _signIn.Current = StubSignInService.WithoutKey;

        Assert.Equal(StubSignInService.Subscription, before.SignIn);
        Assert.Equal(StubSignInService.WithoutKey, launcher.Resolve().SignIn);
    }

    [Fact]
    public void Resolve_WithoutClaudeCode_HasNoExecutable_ButStillTheSignIn()
    {
        Assert.Equal(new ClaudeCliTarget(null, StubSignInService.Subscription), Create(executable: null).Resolve());
    }

    [Fact]
    public void Start_RunsTheExecutable_InTheAssistantFolder_WhichItCreates()
    {
        ClaudeCliLauncher launcher = Create();
        Assert.False(Directory.Exists(_paths.AssistantDirectory));

        launcher.Start(launcher.Resolve(), ["auth", "status"], "typed text");

        ProcessSpec spec = Assert.Single(_runner.Started);
        Assert.Equal(Exe, spec.FileName);
        Assert.Equal(["auth", "status"], spec.Arguments);
        Assert.Equal("typed text", spec.StandardInput);
        Assert.Equal(_paths.AssistantDirectory, spec.WorkingDirectory);
        Assert.True(Directory.Exists(_paths.AssistantDirectory));
    }

    [Fact]
    public void Start_WithTheSubscription_RemovesTheAccountVariables_AndSetsNone()
    {
        ClaudeCliLauncher launcher = Create();

        launcher.Start(launcher.Resolve(), ["--version"], standardInput: null);

        ProcessSpec spec = Assert.Single(_runner.Started);
        Assert.Equal(ClaudeCliEnvironment.RemovedVariables, spec.RemovedEnvironmentVariables);
        Assert.Empty(spec.EnvironmentVariables);
    }

    [Fact]
    public void Start_WithAnApiKey_SetsTheKey_OnTopOfTheSameRemovals()
    {
        _signIn.Current = StubSignInService.WithKey(Key);
        ClaudeCliLauncher launcher = Create();

        launcher.Start(launcher.Resolve(), ["-p"], "Hello");

        ProcessSpec spec = Assert.Single(_runner.Started);
        Assert.Equal(ClaudeCliEnvironment.RemovedVariables, spec.RemovedEnvironmentVariables);
        Assert.Equal([new("ANTHROPIC_API_KEY", Key)], spec.EnvironmentVariables);
        Assert.DoesNotContain(Key, spec.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Start_UsesTheSignInOfTheTarget_NotTheOneSavedSince()
    {
        _signIn.Current = StubSignInService.WithKey(Key);
        ClaudeCliLauncher launcher = Create();
        ClaudeCliTarget target = launcher.Resolve();
        _signIn.Current = StubSignInService.Subscription;

        launcher.Start(target, ["-p"], "Hello");

        Assert.Equal(Key, Assert.Single(_runner.Started).EnvironmentVariables["ANTHROPIC_API_KEY"]);
    }

    [Fact]
    public void Start_WithoutAnExecutable_Throws_AndStartsNothing()
    {
        ClaudeCliLauncher launcher = Create(executable: null);

        Assert.Throws<InvalidOperationException>(() => launcher.Start(launcher.Resolve(), ["--version"], standardInput: null));
        Assert.Empty(_runner.Started);
    }
}
