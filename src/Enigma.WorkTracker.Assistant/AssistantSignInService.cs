using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Core.Storage;

namespace Enigma.WorkTracker.Assistant;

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
