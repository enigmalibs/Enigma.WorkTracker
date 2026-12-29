using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Core.Storage;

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

/// <inheritdoc cref="IAssistantSignInService"/>
public sealed class AssistantSignInService : IAssistantSignInService
{
    internal const string NoApiKeyMessage = "No API key is saved. Enter your Anthropic API key in Settings > Assistant sign-in, or choose your Claude subscription there.";
    internal const string UnreadableApiKeyMessage = "The saved API key cannot be read on this system. Enter it again in Settings > Assistant sign-in.";
    internal const string EmptyApiKeyMessage = "Enter an API key.";
    internal const string MalformedApiKeyMessage = "An API key has no spaces or line breaks. Copy it again from the Claude Console.";
    internal const string TooLongApiKeyMessage = "This is too long to be an API key. Copy it again from the Claude Console.";
    internal const int MaxApiKeyLength = 512;

    private readonly IAppSettingsStore _settings;
    private readonly ISecretProtector _protector;

    public AssistantSignInService(IAppSettingsStore settings, ISecretProtector protector)
    {
        _settings = settings;
        _protector = protector;
    }

    public AssistantAuthentication Authentication => _settings.Current.Assistant.Authentication;

    public bool HasApiKey => !string.IsNullOrWhiteSpace(_settings.Current.Assistant.ApiKey);

    public bool KeyIsEncrypted => _protector.IsEncrypted;

    public AssistantSignIn GetCurrent()
    {
        AssistantSettings settings = _settings.Current.Assistant;
        if (settings.Authentication != AssistantAuthentication.ApiKey)
        {
            return new AssistantSignIn(settings.Authentication, ApiKey: null, Problem: null);
        }

        if (string.IsNullOrWhiteSpace(settings.ApiKey))
        {
            return new AssistantSignIn(AssistantAuthentication.ApiKey, ApiKey: null, NoApiKeyMessage);
        }

        try
        {
            // A key typed by hand into settings.json carries no prefix: it is used as it is.
            string key = SecretFormat.IsProtected(settings.ApiKey) ? _protector.Unprotect(settings.ApiKey) : settings.ApiKey.Trim();
            return key.Length == 0
                ? new AssistantSignIn(AssistantAuthentication.ApiKey, ApiKey: null, NoApiKeyMessage)
                : new AssistantSignIn(AssistantAuthentication.ApiKey, key, Problem: null);
        }
        catch (StorageException)
        {
            // Encrypted for another Windows user, or on another system.
            return new AssistantSignIn(AssistantAuthentication.ApiKey, ApiKey: null, UnreadableApiKeyMessage);
        }
    }

    public Task UseAsync(AssistantAuthentication authentication, CancellationToken cancellationToken = default)
    {
        AssistantSettings current = _settings.Current.Assistant;
        return current.Authentication == authentication
            ? Task.CompletedTask
            : SaveAsync(current with { Authentication = authentication }, cancellationToken);
    }

    public Task SaveApiKeyAsync(string apiKey, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(apiKey);

        string key = apiKey.Trim();
        if (key.Length == 0)
        {
            throw new DomainValidationException(EmptyApiKeyMessage);
        }

        if (key.Any(character => char.IsWhiteSpace(character) || char.IsControl(character)))
        {
            throw new DomainValidationException(MalformedApiKeyMessage);
        }

        if (key.Length > MaxApiKeyLength)
        {
            throw new DomainValidationException(TooLongApiKeyMessage);
        }

        return SaveAsync(_settings.Current.Assistant with { ApiKey = _protector.Protect(key) }, cancellationToken);
    }

    public Task RemoveApiKeyAsync(CancellationToken cancellationToken = default)
    {
        AssistantSettings current = _settings.Current.Assistant;
        return current.ApiKey is null
            ? Task.CompletedTask
            : SaveAsync(current with { ApiKey = null }, cancellationToken);
    }

    private Task SaveAsync(AssistantSettings assistant, CancellationToken cancellationToken)
        => _settings.SaveAsync(_settings.Current with { Assistant = assistant }, cancellationToken);
}
