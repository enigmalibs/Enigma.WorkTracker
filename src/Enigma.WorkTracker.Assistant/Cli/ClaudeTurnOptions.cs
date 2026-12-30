using System;
using Enigma.WorkTracker.Core.Settings;

namespace Enigma.WorkTracker.Assistant.Cli;

/// <summary>What one turn needs besides its prompt.</summary>
/// <param name="Model">A model alias; blank = the CLI's own default.</param>
/// <param name="Resume"><see langword="false"/> for the first turn of a session (<c>--session-id</c>), else <c>--resume</c>.</param>
/// <param name="McpConfigPath">The MCP configuration file of the in-process server; <see langword="null"/> = no tools.</param>
/// <param name="FileAccess">What the turn may do with files.</param>
/// <param name="AppDirectory">The application's home folder; required unless <paramref name="FileAccess"/> is <see cref="AssistantFileAccess.None"/>.</param>
public sealed record ClaudeTurnOptions(
    string SystemPrompt,
    string? Model,
    Guid SessionId,
    bool Resume,
    string? McpConfigPath,
    AssistantFileAccess FileAccess = AssistantFileAccess.None,
    string? AppDirectory = null);
