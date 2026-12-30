using Enigma.WorkTracker.Core.Settings;

namespace Enigma.WorkTracker.Assistant;

/// <summary>
/// How the next Claude Code process signs in. It may hold the API key in clear: it is never logged, and
/// <see cref="ToString"/> never prints the key.
/// </summary>
/// <param name="Authentication">The account chosen in Settings.</param>
/// <param name="ApiKey">The key in clear, only for <see cref="AssistantAuthentication.ApiKey"/> with a saved, readable key.</param>
/// <param name="Problem">Why a turn cannot start, for the user; <see langword="null"/> when it can.</param>
public sealed record AssistantSignIn(AssistantAuthentication Authentication, string? ApiKey, string? Problem)
{
    public override string ToString()
        => $"{nameof(AssistantSignIn)} {{ {nameof(Authentication)} = {Authentication}, HasApiKey = {ApiKey is not null}, {nameof(Problem)} = {Problem} }}";
}
