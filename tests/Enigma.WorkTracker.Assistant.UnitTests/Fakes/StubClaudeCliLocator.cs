using Enigma.WorkTracker.Assistant.Cli;

namespace Enigma.WorkTracker.Assistant.UnitTests.Fakes;

/// <summary>An <see cref="IClaudeCliLocator"/> that finds what the test says; <see langword="null"/> = not installed.</summary>
public sealed class StubClaudeCliLocator(string? executable) : IClaudeCliLocator
{
    public string? Locate() => executable;
}
