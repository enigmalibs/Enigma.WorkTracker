using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Settings;

namespace Enigma.WorkTracker.Assistant;

/// <summary>
/// The Settings page's only entry point to the assistant's sign-in: the choice between an API key and the
/// Claude subscription, and the key itself, which is saved protected and never handed back to a view.
/// </summary>
public interface IAssistantSignInService
{
    /// <summary>The saved choice.</summary>
    AssistantAuthentication Authentication { get; }

    /// <summary>Whether a key is saved, readable on this system or not.</summary>
    bool HasApiKey { get; }

    /// <summary><see langword="true"/> when a saved key is encrypted on this system; <see langword="false"/> when it is stored as typed.</summary>
    bool KeyIsEncrypted { get; }

    /// <summary>The sign-in of a process started now, with the key in clear when there is one.</summary>
    AssistantSignIn GetCurrent();

    /// <summary>Chooses the account the assistant uses, from the next message.</summary>
    Task UseAsync(AssistantAuthentication authentication, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves the key, protected, in place of the one saved before. A key that cannot be one is refused with a
    /// <see cref="DomainValidationException"/> whose message is for the user.
    /// </summary>
    Task SaveApiKeyAsync(string apiKey, CancellationToken cancellationToken = default);

    /// <summary>Forgets the saved key.</summary>
    Task RemoveApiKeyAsync(CancellationToken cancellationToken = default);
}
