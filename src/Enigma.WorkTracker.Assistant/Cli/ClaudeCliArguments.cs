using System;
using System.Collections.Generic;
using System.IO;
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

/// <summary>The command line of one headless Claude Code turn.</summary>
public static class ClaudeCliArguments
{
    /// <summary>The server name of the in-process MCP server, as the model sees it (<c>mcp__worktracker__…</c>).</summary>
    public const string McpServerName = "worktracker";

    /// <summary>The built-in tools of <see cref="AssistantFileAccess.AppDirectory"/>: files only, no shell.</summary>
    public const string AppDirectoryTools = "Read,Write,Edit,Glob,Grep";

    /// <summary>
    /// The built-in tools of <see cref="AssistantFileAccess.Unlimited"/>: Claude Code's working tools, without
    /// the scheduling, workflow and deferred-tool ones a one-turn process cannot use. A name the installed CLI
    /// does not offer is dropped by the CLI.
    /// </summary>
    public const string UnlimitedTools = "Task,Bash,PowerShell,Read,Write,Edit,Glob,Grep,NotebookEdit,WebFetch,WebSearch";

    /// <summary>The parts of the home folder that <see cref="AssistantFileAccess.AppDirectory"/> may not change.</summary>
    public static readonly IReadOnlyList<string> ProtectedAppPaths = ["data/**", "logs/**", "assistant/**", "settings.json*"];

    /// <summary>
    /// The parts of the home folder that <see cref="AssistantFileAccess.AppDirectory"/> may not even read: the
    /// settings file holds the API key, which is plain text wherever the system offers no encryption.
    /// </summary>
    public static readonly IReadOnlyList<string> UnreadableAppPaths = ["settings.json*"];

    /// <summary>
    /// Headless, streamed as JSON lines, with none of the user's settings, skills or other MCP servers, and
    /// the in-process server's tools pre-approved. The built-in tools depend on
    /// <see cref="ClaudeTurnOptions.FileAccess"/>: none; files confined to the home folder; or Claude Code's
    /// tools with every permission check bypassed. Never <c>--bare</c>: it disables the subscription login,
    /// and the same command line serves both sign-ins.
    /// </summary>
    public static IReadOnlyList<string> Build(ClaudeTurnOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        List<string> arguments =
        [
            "-p",
            "--output-format", "stream-json",
            "--verbose",
            "--include-partial-messages",
        ];

        AddToolArguments(arguments, options);

        arguments.AddRange(
        [
            "--disable-slash-commands",
            "--setting-sources", string.Empty,
            "--strict-mcp-config",
            "--permission-prompts", "none",
            "--system-prompt", options.SystemPrompt,
        ]);

        if (!string.IsNullOrEmpty(options.McpConfigPath))
        {
            arguments.AddRange(["--mcp-config", options.McpConfigPath, "--allowedTools", "mcp__" + McpServerName]);
        }

        if (!string.IsNullOrWhiteSpace(options.Model))
        {
            arguments.AddRange(["--model", options.Model.Trim()]);
        }

        arguments.AddRange([options.Resume ? "--resume" : "--session-id", options.SessionId.ToString("D")]);
        return arguments;
    }

    /// <summary>
    /// A path as Claude Code's permission rules spell an absolute path: forward slashes behind <c>//</c>, and on
    /// Windows the drive letter in lower case (<c>C:\Users\me</c> → <c>//c/Users/me</c>).
    /// </summary>
    internal static string ToRulePath(string path)
    {
        string full = path.Replace('\\', '/').TrimEnd('/');
        if (full.Length >= 2 && full[1] == ':' && char.IsAsciiLetter(full[0]))
        {
            return "//" + char.ToLowerInvariant(full[0]) + full[2..];
        }

        return full.StartsWith("//", StringComparison.Ordinal) ? full : "/" + full;
    }

    private static void AddToolArguments(List<string> arguments, ClaudeTurnOptions options)
    {
        switch (options.FileAccess)
        {
            case AssistantFileAccess.None:
                arguments.AddRange(["--tools", string.Empty]);
                break;

            case AssistantFileAccess.AppDirectory:
                string root = RequireAppDirectory(options);
                string rulesRoot = ToRulePath(root);
                arguments.AddRange(
                [
                    "--restricted",
                    "--tools", AppDirectoryTools,
                    "--add-dir", root,
                    "--permission-mode", "acceptEdits",
                    "--disallowedTools",
                ]);
                foreach (string tool in (string[])["Edit", "Write"])
                {
                    foreach (string protectedPath in ProtectedAppPaths)
                    {
                        arguments.Add($"{tool}({rulesRoot}/{protectedPath})");
                    }
                }

                foreach (string unreadablePath in UnreadableAppPaths)
                {
                    arguments.Add($"Read({rulesRoot}/{unreadablePath})");
                }

                break;

            case AssistantFileAccess.Unlimited:
                RequireAppDirectory(options);
                arguments.AddRange(["--tools", UnlimitedTools, "--dangerously-skip-permissions"]);
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(options), options.FileAccess, "Unknown file access level.");
        }
    }

    private static string RequireAppDirectory(ClaudeTurnOptions options)
        => string.IsNullOrWhiteSpace(options.AppDirectory)
            ? throw new ArgumentException($"{nameof(ClaudeTurnOptions.AppDirectory)} is required when file access is {options.FileAccess}.", nameof(options))
            : Path.GetFullPath(options.AppDirectory);
}
