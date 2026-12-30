namespace Enigma.WorkTracker.Assistant.Cli;

/// <summary>The Claude Code to start now, as the settings describe it.</summary>
/// <param name="Executable">The native executable, or <see langword="null"/> when Claude Code is not found.</param>
/// <param name="SignIn">The account its processes use.</param>
public sealed record ClaudeCliTarget(string? Executable, AssistantSignIn SignIn);
