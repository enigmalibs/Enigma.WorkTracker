using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Enigma.WorkTracker.Core.Settings;

namespace Enigma.WorkTracker.Assistant.Cli;

/// <summary>
/// The environment of a Claude Code process: which account it uses is decided by these variables and by
/// nothing else the application passes.
/// </summary>
public static class ClaudeCliEnvironment
{
    /// <summary>The variable Claude Code reads an Anthropic API key from; it wins over a stored subscription login.</summary>
    public const string ApiKeyVariable = "ANTHROPIC_API_KEY";

    /// <summary>
    /// Always taken out of the inherited environment: a key, a token, a base URL or a cloud provider found
    /// there would bill another account than the one chosen in Settings, or send a saved key elsewhere
    /// than to Anthropic.
    /// </summary>
    public static readonly IReadOnlyList<string> RemovedVariables =
    [
        ApiKeyVariable,
        "ANTHROPIC_AUTH_TOKEN",
        "ANTHROPIC_BASE_URL",
        "CLAUDE_CODE_USE_BEDROCK",
        "CLAUDE_CODE_USE_VERTEX",
        "CLAUDE_CODE_USE_FOUNDRY",
    ];

    /// <summary>
    /// Set after the removals: the saved key for <see cref="AssistantAuthentication.ApiKey"/>, nothing for
    /// the subscription, whose login Claude Code keeps itself.
    /// </summary>
    public static IReadOnlyDictionary<string, string> SetVariables(AssistantSignIn signIn)
    {
        ArgumentNullException.ThrowIfNull(signIn);

        return signIn is { Authentication: AssistantAuthentication.ApiKey, ApiKey: { Length: > 0 } key }
            ? new Dictionary<string, string> { [ApiKeyVariable] = key }
            : ReadOnlyDictionary<string, string>.Empty;
    }
}
