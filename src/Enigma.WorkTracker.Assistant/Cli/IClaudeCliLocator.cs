namespace Enigma.WorkTracker.Assistant.Cli;

/// <summary>Finds the Claude Code executable.</summary>
public interface IClaudeCliLocator
{
    /// <summary>The native Claude Code executable, or <see langword="null"/> when none is found.</summary>
    string? Locate();
}
