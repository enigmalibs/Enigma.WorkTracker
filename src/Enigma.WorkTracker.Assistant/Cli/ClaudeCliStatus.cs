using Enigma.WorkTracker.Core.Settings;

namespace Enigma.WorkTracker.Assistant.Cli;

/// <summary>
/// Whether Claude Code is installed and can sign in the way Settings ask for. Never carries the account's
/// e-mail or organization, nor an API key.
/// </summary>
/// <param name="Authentication">The sign-in the check was made for.</param>
/// <param name="IsLoggedIn">
/// For the subscription, what Claude Code says of its own login; for an API key, whether a readable key is
/// saved (Claude Code cannot tell whether Anthropic accepts it before a message is sent).
/// </param>
/// <param name="AuthMethod"><c>claude.ai</c> for the subscription login, <c>api_key</c> for a saved key.</param>
/// <param name="SignInProblem">Why the chosen sign-in cannot be used, for the user; <see langword="null"/> when it can.</param>
/// <param name="Problem">What could not be checked, for the user; <see langword="null"/> when everything was read.</param>
public sealed record ClaudeCliStatus(
    bool IsInstalled,
    string? ExecutablePath,
    string? Version,
    AssistantAuthentication Authentication,
    bool IsLoggedIn,
    string? AuthMethod,
    string? SubscriptionType,
    string? SignInProblem,
    string? Problem)
{
    /// <summary>What Claude Code calls the login of a Claude subscription.</summary>
    public const string SubscriptionAuthMethod = "claude.ai";

    /// <summary>What Claude Code calls a sign-in with an API key.</summary>
    public const string ApiKeyAuthMethod = "api_key";

    /// <summary>Installed, and signed in with the account chosen in Settings: the assistant can answer.</summary>
    public bool IsReady
        => IsInstalled
           && IsLoggedIn
           && AuthMethod == (Authentication == AssistantAuthentication.Subscription ? SubscriptionAuthMethod : ApiKeyAuthMethod);
}
