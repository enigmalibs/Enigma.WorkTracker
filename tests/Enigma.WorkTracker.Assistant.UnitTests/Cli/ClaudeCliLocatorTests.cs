using System;
using System.Collections.Generic;
using Enigma.WorkTracker.Assistant.Cli;
using Enigma.WorkTracker.Assistant.UnitTests.Fakes;
using Enigma.WorkTracker.Core.Settings;
using Xunit;

namespace Enigma.WorkTracker.Assistant.UnitTests.Cli;

public sealed class ClaudeCliLocatorTests
{
    private const string Profile = @"C:\Users\me";
    private static readonly string ProfileExe = System.IO.Path.Combine(Profile, ".local", "bin", "claude.exe");

    /// <summary>The name the locator builds for a directory, whose separator is the running system's.</summary>
    private static string ExeIn(string directory) => System.IO.Path.Combine(directory, "claude.exe");

    private static ClaudeCliLocator Create(string? configured, string? path, params string[] existing)
    {
        HashSet<string> files = new(existing, StringComparer.OrdinalIgnoreCase);
        FakeAppSettingsStore settings = new(new AppSettings { Assistant = new AssistantSettings { ClaudeExecutablePath = configured } });
        return new ClaudeCliLocator(settings, name => name == "PATH" ? path : null, files.Contains, Profile, isWindows: true);
    }

    [Fact]
    public void ConfiguredPath_Wins_WhenTheFileExists()
    {
        ClaudeCliLocator locator = Create(@"D:\tools\claude.exe", @"C:\bin", @"D:\tools\claude.exe", ExeIn(@"C:\bin"), ProfileExe);

        Assert.Equal(@"D:\tools\claude.exe", locator.Locate());
    }

    [Fact]
    public void ConfiguredPath_ThatDoesNotExist_FallsBackToPath()
    {
        Assert.Equal(ExeIn(@"C:\bin"), Create(@"D:\missing\claude.exe", @"C:\bin", ExeIn(@"C:\bin")).Locate());
    }

    [Fact]
    public void Path_IsSearchedInOrder()
    {
        ClaudeCliLocator locator = Create(null, @"C:\first;""C:\second"";;C:\third", ExeIn(@"C:\second"), ExeIn(@"C:\third"), ProfileExe);

        Assert.Equal(ExeIn(@"C:\second"), locator.Locate());
    }

    [Fact]
    public void ProfileLocalBin_IsTheLastResort()
    {
        Assert.Equal(ProfileExe, Create(null, @"C:\bin", ProfileExe).Locate());
    }

    [Fact]
    public void NothingFound_IsNull()
    {
        Assert.Null(Create(null, null).Locate());
    }

    [Theory]
    [InlineData(@"C:\npm\claude.cmd")]
    [InlineData(@"C:\npm\claude.bat")]
    [InlineData(@"C:\npm\claude.ps1")]
    public void ScriptShims_AreNeverReturned(string shim)
    {
        // A configured shim is ignored; PATH only looks for claude.exe, so the shim beside it is not found either.
        Assert.Null(Create(shim, @"C:\npm", shim, @"C:\npm\claude.cmd").Locate());
    }

    [Fact]
    public void OutsideWindows_LooksForClaudeWithoutExtension()
    {
        FakeAppSettingsStore settings = new();
        HashSet<string> files = [System.IO.Path.Combine("/usr/local/bin", "claude")];
        ClaudeCliLocator locator = new(settings, name => name == "PATH" ? "/usr/bin:/usr/local/bin" : null, files.Contains, "/home/me", isWindows: false);

        Assert.Equal(System.IO.Path.Combine("/usr/local/bin", "claude"), locator.Locate());
    }
}
