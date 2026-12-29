using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.WorkTracker.Assistant;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Desktop.Presentation;
using Enigma.WorkTracker.Desktop.Services;

namespace Enigma.WorkTracker.Desktop.ViewModels.Settings;

/// <summary>
/// The account the assistant's messages are billed to: an Anthropic API key or the Claude subscription. The
/// choice is saved at once and used from the next message. The key is saved on request, and never shown
/// again: the box holds only what is being typed.
/// </summary>
public sealed class AssistantSignInSettingsViewModel : ObservableObject
{
    internal const string ApiKeyDescription = "Each message is billed to your Anthropic API account, at the model's price per token. Claude Code must be installed; it does not need to be signed in.";
    internal const string SubscriptionDescription = "The assistant uses the Claude subscription Claude Code is signed in with. Its usage counts against your plan's limits.";
    internal const string NoKeyText = "No key is saved. Create one in the Claude Console (platform.claude.com), under API keys.";
    internal const string KeySavedText = "A key is saved. Enter another one to replace it.";
    internal const string KeyUnreadableText = "A key is saved, but it cannot be read on this system. Enter it again.";
    internal const string RemoveTitle = "Remove the API key";
    internal const string RemoveMessage = "The assistant will not answer until you enter a key again or choose your Claude subscription.";

    private readonly IAssistantSignInService _signIn;
    private readonly IUserFeedback _feedback;
    private bool _loading;

    public AssistantSignInSettingsViewModel(IAssistantSignInService signIn, IUserFeedback feedback)
    {
        _signIn = signIn;
        _feedback = feedback;

        Options =
        [
            new(AssistantAuthentication.ApiKey, "Anthropic API key"),
            new(AssistantAuthentication.Subscription, "Claude subscription"),
        ];
        SaveKeyCommand = new AsyncRelayCommand(OnSaveKeyAsync, () => !string.IsNullOrWhiteSpace(ApiKey));
        RemoveKeyCommand = new AsyncRelayCommand(OnRemoveKeyAsync, () => HasKey);

        _loading = true;
        SelectedOption = Options.FirstOrDefault(option => option.Value == signIn.Authentication) ?? Options[0];
        _loading = false;
        RefreshKeyState();
    }

    public IReadOnlyList<EditorOption<AssistantAuthentication>> Options { get; }

    public EditorOption<AssistantAuthentication>? SelectedOption
    {
        get;
        set
        {
            if (!SetProperty(ref field, value))
            {
                return;
            }

            OnPropertyChanged(nameof(Description));
            OnPropertyChanged(nameof(IsApiKey));
            OnPropertyChanged(nameof(IsSubscription));
            OnPropertyChanged(nameof(ShowsUnusedKeyNote));
            if (!_loading && value is not null)
            {
                _ = UseAsync(value.Value);
            }
        }
    }

    public string Description => IsSubscription ? SubscriptionDescription : ApiKeyDescription;

    public bool IsApiKey => SelectedOption?.Value == AssistantAuthentication.ApiKey;

    public bool IsSubscription => SelectedOption?.Value == AssistantAuthentication.Subscription;

    /// <summary>What is being typed; never the saved key.</summary>
    public string ApiKey
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                SaveKeyCommand.NotifyCanExecuteChanged();
            }
        }
    } = string.Empty;

    public bool HasKey
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(ShowsUnusedKeyNote));
                RemoveKeyCommand.NotifyCanExecuteChanged();
            }
        }
    }

    /// <summary>The subscription is chosen while a key is still saved: the key box, and its Remove button, are hidden then.</summary>
    public bool ShowsUnusedKeyNote => IsSubscription && HasKey;

    public string KeyStateText { get; private set => SetProperty(ref field, value); } = NoKeyText;

    /// <summary><see langword="true"/> where the system offers no encryption for the saved key.</summary>
    public bool ShowsUnencryptedWarning => !_signIn.KeyIsEncrypted;

    public AsyncRelayCommand SaveKeyCommand { get; }

    public AsyncRelayCommand RemoveKeyCommand { get; }

    private void RefreshKeyState()
    {
        HasKey = _signIn.HasApiKey;

        // Only the problem is read from the sign-in: the key it carries is not kept here.
        bool unreadable = HasKey && IsApiKey && _signIn.GetCurrent().Problem is not null;
        KeyStateText = !HasKey ? NoKeyText : unreadable ? KeyUnreadableText : KeySavedText;
    }

    private async Task UseAsync(AssistantAuthentication authentication)
    {
        try
        {
            await _signIn.UseAsync(authentication);
            RefreshKeyState();
        }
        catch (Exception exception)
        {
            _feedback.Error($"The assistant's sign-in could not be saved: {exception.Message}", exception);
        }
    }

    private async Task OnSaveKeyAsync()
    {
        try
        {
            await _signIn.SaveApiKeyAsync(ApiKey);
        }
        catch (DomainValidationException exception)
        {
            _feedback.Warning(exception.Message);
            return;
        }
        catch (Exception exception)
        {
            _feedback.Error($"The API key could not be saved: {exception.Message}", exception);
            return;
        }

        ApiKey = string.Empty;
        RefreshKeyState();
        _feedback.Success("The API key is saved.");
    }

    private async Task OnRemoveKeyAsync()
    {
        if (!await _feedback.ConfirmAsync(RemoveTitle, RemoveMessage, "Remove"))
        {
            return;
        }

        try
        {
            await _signIn.RemoveApiKeyAsync();
        }
        catch (Exception exception)
        {
            _feedback.Error($"The API key could not be removed: {exception.Message}", exception);
            return;
        }

        RefreshKeyState();
        _feedback.Success("The API key is removed.");
    }
}
