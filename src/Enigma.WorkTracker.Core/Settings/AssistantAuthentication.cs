namespace Enigma.WorkTracker.Core.Settings;

/// <summary>The account the assistant's messages are billed to.</summary>
public enum AssistantAuthentication
{
    /// <summary>An Anthropic API key, saved in the settings: each message is billed to the API account.</summary>
    ApiKey,

    /// <summary>The Claude subscription Claude Code is signed in with: usage counts against the plan's limits.</summary>
    Subscription,
}
