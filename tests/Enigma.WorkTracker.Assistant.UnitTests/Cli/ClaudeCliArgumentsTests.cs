using System;
using System.Collections.Generic;
using System.IO;
using Enigma.WorkTracker.Assistant.Cli;
using Enigma.WorkTracker.Core.Settings;
using Xunit;

namespace Enigma.WorkTracker.Assistant.UnitTests.Cli;

public sealed class ClaudeCliArgumentsTests
{
    private static readonly Guid Session = new("a2ea0000-0000-0000-0000-000000000001");

    private static readonly string[] Common =
    [
        "-p", "--output-format", "stream-json", "--verbose", "--include-partial-messages",
        "--tools", "", "--disable-slash-commands", "--setting-sources", "", "--strict-mcp-config",
        "--permission-prompts", "none", "--system-prompt", "Be helpful.",
    ];

    [Fact]
    public void FirstTurn_WithMcpAndModel()
    {
        IReadOnlyList<string> arguments = ClaudeCliArguments.Build(new ClaudeTurnOptions("Be helpful.", "opus", Session, Resume: false, @"C:\home\assistant\mcp-config.json"));

        Assert.Equal(
            [.. Common, "--mcp-config", @"C:\home\assistant\mcp-config.json", "--allowedTools", "mcp__worktracker", "--model", "opus", "--session-id", "a2ea0000-0000-0000-0000-000000000001"],
            arguments);
    }

    [Fact]
    public void LaterTurn_Resumes()
    {
        IReadOnlyList<string> arguments = ClaudeCliArguments.Build(new ClaudeTurnOptions("Be helpful.", "haiku", Session, Resume: true, McpConfigPath: null));

        Assert.Equal([.. Common, "--model", "haiku", "--resume", "a2ea0000-0000-0000-0000-000000000001"], arguments);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void BlankModel_LeavesTheCliDefault(string? model)
    {
        IReadOnlyList<string> arguments = ClaudeCliArguments.Build(new ClaudeTurnOptions("Be helpful.", model, Session, Resume: false, McpConfigPath: null));

        Assert.Equal([.. Common, "--session-id", "a2ea0000-0000-0000-0000-000000000001"], arguments);
    }

    [Theory]
    [InlineData(false, null)]
    [InlineData(true, "mcp.json")]
    public void NeverBareNorSkippingPermissions(bool resume, string? mcp)
    {
        IReadOnlyList<string> arguments = ClaudeCliArguments.Build(new ClaudeTurnOptions("x", "opus", Session, resume, mcp));

        Assert.DoesNotContain("--bare", arguments);
        Assert.DoesNotContain("--dangerously-skip-permissions", arguments);
    }

    [Fact]
    public void NoFileAccess_IgnoresTheAppDirectory()
    {
        IReadOnlyList<string> arguments = ClaudeCliArguments.Build(new ClaudeTurnOptions("Be helpful.", null, Session, Resume: false, McpConfigPath: null, AssistantFileAccess.None, @"C:\home"));

        Assert.Equal([.. Common, "--session-id", "a2ea0000-0000-0000-0000-000000000001"], arguments);
    }

    [Fact]
    public void AppDirectory_ConfinesTheFileTools_ToTheHomeFolder_AndProtectsWorkTrackersOwnFiles()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Windows paths.");

        IReadOnlyList<string> arguments = ClaudeCliArguments.Build(
            new ClaudeTurnOptions("Be helpful.", "opus", Session, Resume: false, "mcp.json", AssistantFileAccess.AppDirectory, @"C:\Users\me\AppData\Roaming\Enigma.WorkTracker"));

        Assert.Equal(
            [
                "-p", "--output-format", "stream-json", "--verbose", "--include-partial-messages",
                "--restricted",
                "--tools", "Read,Write,Edit,Glob,Grep",
                "--add-dir", @"C:\Users\me\AppData\Roaming\Enigma.WorkTracker",
                "--permission-mode", "acceptEdits",
                "--disallowedTools",
                "Edit(//c/Users/me/AppData/Roaming/Enigma.WorkTracker/data/**)",
                "Edit(//c/Users/me/AppData/Roaming/Enigma.WorkTracker/logs/**)",
                "Edit(//c/Users/me/AppData/Roaming/Enigma.WorkTracker/assistant/**)",
                "Edit(//c/Users/me/AppData/Roaming/Enigma.WorkTracker/settings.json*)",
                "Write(//c/Users/me/AppData/Roaming/Enigma.WorkTracker/data/**)",
                "Write(//c/Users/me/AppData/Roaming/Enigma.WorkTracker/logs/**)",
                "Write(//c/Users/me/AppData/Roaming/Enigma.WorkTracker/assistant/**)",
                "Write(//c/Users/me/AppData/Roaming/Enigma.WorkTracker/settings.json*)",
                "Read(//c/Users/me/AppData/Roaming/Enigma.WorkTracker/settings.json*)",
                "--disable-slash-commands", "--setting-sources", "", "--strict-mcp-config",
                "--permission-prompts", "none", "--system-prompt", "Be helpful.",
                "--mcp-config", "mcp.json", "--allowedTools", "mcp__worktracker",
                "--model", "opus", "--session-id", "a2ea0000-0000-0000-0000-000000000001",
            ],
            arguments);
        Assert.DoesNotContain("--dangerously-skip-permissions", arguments);
    }

    [Fact]
    public void AppDirectory_MayNotReadTheSettingsFile_WhichHoldsTheApiKey()
    {
        string home = Path.Combine(Path.GetTempPath(), "worktracker-home");

        List<string> arguments = [.. ClaudeCliArguments.Build(new ClaudeTurnOptions("x", null, Session, Resume: false, McpConfigPath: null, AssistantFileAccess.AppDirectory, home))];

        string rule = $"Read({ClaudeCliArguments.ToRulePath(Path.GetFullPath(home))}/settings.json*)";
        Assert.InRange(arguments.IndexOf(rule), arguments.IndexOf("--disallowedTools") + 1, arguments.IndexOf("--disable-slash-commands") - 1);
        Assert.Single(arguments, argument => argument.StartsWith("Read(", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(AssistantFileAccess.None)]
    [InlineData(AssistantFileAccess.Unlimited)]
    public void TheOtherLevels_CarryNoReadRule(AssistantFileAccess access)
    {
        IReadOnlyList<string> arguments = ClaudeCliArguments.Build(new ClaudeTurnOptions("x", null, Session, Resume: false, McpConfigPath: null, access, Path.GetTempPath()));

        Assert.DoesNotContain(arguments, argument => argument.StartsWith("Read(", StringComparison.Ordinal));
    }

    [Fact]
    public void Unlimited_GivesClaudeCodesTools_AndBypassesThePermissionChecks()
    {
        IReadOnlyList<string> arguments = ClaudeCliArguments.Build(
            new ClaudeTurnOptions("Be helpful.", null, Session, Resume: true, "mcp.json", AssistantFileAccess.Unlimited, @"C:\home"));

        Assert.Equal(
            [
                "-p", "--output-format", "stream-json", "--verbose", "--include-partial-messages",
                "--tools", "Task,Bash,PowerShell,Read,Write,Edit,Glob,Grep,NotebookEdit,WebFetch,WebSearch",
                "--dangerously-skip-permissions",
                "--disable-slash-commands", "--setting-sources", "", "--strict-mcp-config",
                "--permission-prompts", "none", "--system-prompt", "Be helpful.",
                "--mcp-config", "mcp.json", "--allowedTools", "mcp__worktracker",
                "--resume", "a2ea0000-0000-0000-0000-000000000001",
            ],
            arguments);
        Assert.DoesNotContain("--bare", arguments);
        Assert.DoesNotContain("--restricted", arguments);
    }

    [Theory]
    [InlineData(AssistantFileAccess.AppDirectory, null)]
    [InlineData(AssistantFileAccess.AppDirectory, "  ")]
    [InlineData(AssistantFileAccess.Unlimited, null)]
    public void FileAccess_WithoutTheAppDirectory_Throws(AssistantFileAccess access, string? appDirectory)
    {
        Assert.Throws<ArgumentException>(() => ClaudeCliArguments.Build(new ClaudeTurnOptions("x", null, Session, Resume: false, McpConfigPath: null, access, appDirectory)));
    }

    [Theory]
    [InlineData(@"C:\Users\me\Enigma.WorkTracker", "//c/Users/me/Enigma.WorkTracker")]
    [InlineData(@"D:\data\", "//d/data")]
    [InlineData("/home/me/.worktracker", "//home/me/.worktracker")]
    [InlineData("/home/me/.worktracker/", "//home/me/.worktracker")]
    public void RulePaths_UsePosixFormBehindTwoSlashes(string path, string expected)
    {
        Assert.Equal(expected, ClaudeCliArguments.ToRulePath(path));
    }
}
