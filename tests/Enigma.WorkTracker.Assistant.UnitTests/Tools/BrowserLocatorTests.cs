using System.Collections.Generic;
using System.IO;
using Enigma.WorkTracker.Assistant.Tools;
using Xunit;

namespace Enigma.WorkTracker.Assistant.UnitTests.Tools;

public sealed class BrowserLocatorTests
{
    private static readonly Dictionary<string, string?> Windows = new()
    {
        ["ProgramFiles(x86)"] = @"C:\Program Files (x86)",
        ["ProgramFiles"] = @"C:\Program Files",
        ["LocalAppData"] = @"C:\Users\me\AppData\Local",
        ["PATH"] = @"C:\Windows;C:\tools",
    };

    private static BrowserLocator Create(Dictionary<string, string?> environment, params string[] existing)
        => new(name => environment.GetValueOrDefault(name), new HashSet<string>(existing).Contains, isWindows: environment.ContainsKey("ProgramFiles"));

    [Fact]
    public void Windows_PrefersEdge()
    {
        string edge = Path.Combine(@"C:\Program Files (x86)", "Microsoft", "Edge", "Application", "msedge.exe");
        string chrome = Path.Combine(@"C:\Program Files", "Google", "Chrome", "Application", "chrome.exe");

        Assert.Equal(edge, Create(Windows, chrome, edge).Locate());
    }

    [Fact]
    public void Windows_FallsBackToChrome_ThenToPath()
    {
        string chrome = Path.Combine(@"C:\Users\me\AppData\Local", "Google", "Chrome", "Application", "chrome.exe");
        string onPath = Path.Combine(@"C:\tools", "chrome.exe");

        Assert.Equal(chrome, Create(Windows, onPath, chrome).Locate());
        Assert.Equal(onPath, Create(Windows, onPath).Locate());
    }

    [Fact]
    public void Unix_LooksInPath()
    {
        Dictionary<string, string?> unix = new() { ["PATH"] = "/usr/local/bin:/usr/bin" };
        string chromium = Path.Combine("/usr/bin", "chromium");

        Assert.Equal(chromium, Create(unix, chromium).Locate());
    }

    [Fact]
    public void Nothing_IsNull()
    {
        Assert.Null(Create(Windows).Locate());
    }
}
