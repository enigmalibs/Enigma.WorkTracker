namespace Enigma.WorkTracker.Core.Settings;

/// <summary>How the assistant reaches Claude Code, and which account pays for its messages.</summary>
public sealed record AssistantSettings
{
    /// <summary>The Claude Code executable; <see langword="null"/> = auto-detect.</summary>
    public string? ClaudeExecutablePath { get; init; }

    /// <summary>The model alias passed to Claude Code; empty = the CLI's own default.</summary>
    public string Model { get; init; } = DefaultModel;

    /// <summary>
    /// What the assistant may do with files. <see cref="AssistantFileAccess.None"/> by default: the model
    /// reads text (follow-up notes) that anyone could have written, and the other levels let it act on disk.
    /// </summary>
    public AssistantFileAccess FileAccess { get; init; }

    /// <summary>
    /// The account the assistant uses. <see cref="AssistantAuthentication.ApiKey"/> on first use; a settings
    /// file written before this value existed reads as <see cref="AssistantAuthentication.Subscription"/>,
    /// the only sign-in there was.
    /// </summary>
    public AssistantAuthentication Authentication { get; init; } = AssistantAuthentication.ApiKey;

    /// <summary>
    /// The Anthropic API key, stored protected (see <c>ISecretProtector</c>). Unused by
    /// <see cref="AssistantAuthentication.Subscription"/>.
    /// </summary>
    public string? ApiKey { get; init; }

    public const string DefaultModel = "opus";
}
