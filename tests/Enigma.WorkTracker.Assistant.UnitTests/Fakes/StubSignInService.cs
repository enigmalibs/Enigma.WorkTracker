using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Settings;

namespace Enigma.WorkTracker.Assistant.UnitTests.Fakes;

/// <summary>An <see cref="IAssistantSignInService"/> whose answer the test sets; it saves nothing.</summary>
public sealed class StubSignInService : IAssistantSignInService
{
    /// <summary>Signed in with the Claude subscription.</summary>
    public static readonly AssistantSignIn Subscription = new(AssistantAuthentication.Subscription, ApiKey: null, Problem: null);

    /// <summary>The API key is chosen and none is saved.</summary>
    public static readonly AssistantSignIn WithoutKey = new(AssistantAuthentication.ApiKey, ApiKey: null, AssistantSignInService.NoApiKeyMessage);

    public StubSignInService(AssistantSignIn? current = null)
    {
        Current = current ?? Subscription;
    }

    public AssistantSignIn Current { get; set; }

    public AssistantAuthentication Authentication => Current.Authentication;

    public bool HasApiKey => Current.ApiKey is not null;

    public bool KeyIsEncrypted => false;

    /// <summary>Signed in with this API key.</summary>
    public static AssistantSignIn WithKey(string apiKey) => new(AssistantAuthentication.ApiKey, apiKey, Problem: null);

    public AssistantSignIn GetCurrent() => Current;

    public Task UseAsync(AssistantAuthentication authentication, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public Task SaveApiKeyAsync(string apiKey, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public Task RemoveApiKeyAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
}
