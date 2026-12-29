using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Assistant.Cli;
using Xunit;

namespace Enigma.WorkTracker.Assistant.UnitTests.Cli;

/// <summary>Real child processes: the system's own shell, echoing what it finds in its environment.</summary>
public sealed class SystemProcessRunnerTests : IDisposable
{
    private readonly string _inherited = "WT_TEST_INHERITED_" + Guid.NewGuid().ToString("N").ToUpperInvariant();
    private readonly string _added = "WT_TEST_ADDED_" + Guid.NewGuid().ToString("N").ToUpperInvariant();

    public SystemProcessRunnerTests()
    {
        // What the application's own environment would hold: a variable the child must not receive as it is.
        Environment.SetEnvironmentVariable(_inherited, "from-the-parent");
    }

    public void Dispose() => Environment.SetEnvironmentVariable(_inherited, null);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AChild_InheritsTheEnvironment_ByDefault()
    {
        Assert.Equal($"[from-the-parent][{Unset(_added)}]", await EchoAsync(removed: [], set: []));
    }

    [Fact]
    public async Task ARemovedVariable_DoesNotReachTheChild()
    {
        Assert.Equal($"[{Unset(_inherited)}][{Unset(_added)}]", await EchoAsync(removed: [_inherited], set: []));
    }

    [Fact]
    public async Task ASetVariable_ReachesTheChild()
    {
        Assert.Equal("[from-the-parent][from-the-spec]", await EchoAsync(removed: [], set: new() { [_added] = "from-the-spec" }));
    }

    [Fact]
    public async Task AVariableRemovedAndSet_HasTheValueOfTheSpec_NotTheInheritedOne()
    {
        // The API key's path: the inherited ANTHROPIC_API_KEY is removed, then the saved key is set.
        Assert.Equal($"[from-the-spec][{Unset(_added)}]", await EchoAsync(removed: [_inherited], set: new() { [_inherited] = "from-the-spec" }));
    }

    [Fact]
    public async Task ReadingTheErrors_OfAChildThatGoesOn_CanBeStopped()
    {
        ProcessSpec spec = OperatingSystem.IsWindows()
            ? new ProcessSpec("cmd.exe", ["/d", "/c", "ping -n 30 127.0.0.1"], Path.GetTempPath(), [], StandardInput: null)
            : new ProcessSpec("/bin/sh", ["-c", "sleep 30"], Path.GetTempPath(), [], StandardInput: null);
        await using IRunningProcess process = new SystemProcessRunner().Start(spec);
        using CancellationTokenSource stop = new(TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => process.ReadErrorAsync(stop.Token));
        process.Kill();
    }

    // cmd.exe leaves the name of an undefined variable as it is; a POSIX shell expands it to nothing.
    private static string Unset(string variable) => OperatingSystem.IsWindows() ? $"%{variable}%" : string.Empty;

    private async Task<string> EchoAsync(IReadOnlyList<string> removed, Dictionary<string, string> set)
    {
        ProcessSpec spec = OperatingSystem.IsWindows()
            ? new ProcessSpec("cmd.exe", ["/d", "/c", $"echo [%{_inherited}%][%{_added}%]"], Path.GetTempPath(), removed, StandardInput: null)
            : new ProcessSpec("/bin/sh", ["-c", $"echo \"[${_inherited}][${_added}]\""], Path.GetTempPath(), removed, StandardInput: null);

        await using IRunningProcess process = new SystemProcessRunner().Start(spec with { EnvironmentVariables = set });
        List<string> lines = [];
        await foreach (string line in process.ReadLinesAsync(Ct))
        {
            lines.Add(line);
        }

        Assert.Equal(0, await process.WaitForExitAsync(Ct));
        return Assert.Single(lines).Trim();
    }
}
