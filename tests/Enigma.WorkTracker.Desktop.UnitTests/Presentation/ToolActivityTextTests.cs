using System.Linq;
using System.Reflection;
using Enigma.WorkTracker.Assistant.Mcp;
using Enigma.WorkTracker.Desktop.Presentation;
using ModelContextProtocol.Server;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Presentation;

public sealed class ToolActivityTextTests
{
    [Fact]
    public void AToolOfTheApplication_IsFoundWithAndWithoutItsPrefix()
    {
        Assert.Equal(("Reading a topic…", "Read a topic"), ToolActivityText.For("mcp__worktracker__get_topic"));
        Assert.Equal(("Reading a topic…", "Read a topic"), ToolActivityText.For("get_topic"));
    }

    [Fact]
    public void ABuiltInTool_IsFound() => Assert.Equal(("Running a command…", "Ran a command"), ToolActivityText.For("Bash"));

    [Fact]
    public void AnUnknownTool_IsItsPlainName() => Assert.Equal(("make coffee", "make coffee"), ToolActivityText.For("make_coffee"));

    /// <summary>A tool added to the server without a label would show its raw name in the chat.</summary>
    [Fact]
    public void EveryToolOfTheServer_HasALabel()
    {
        string[] tools =
        [
            .. typeof(WorkTrackerMcpTools)
                .GetMethods(BindingFlags.Instance | BindingFlags.Public)
                .Select(method => method.GetCustomAttribute<McpServerToolAttribute>()?.Name)
                .OfType<string>(),
        ];

        Assert.All(tools, tool => Assert.NotEqual(tool.Replace('_', ' '), ToolActivityText.For(tool).Running), throwIfEmpty: true);
    }
}
