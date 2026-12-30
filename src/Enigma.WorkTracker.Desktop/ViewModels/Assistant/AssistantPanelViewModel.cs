using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.WorkTracker.Assistant;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Desktop.Presentation;
using Enigma.WorkTracker.Desktop.Services;

namespace Enigma.WorkTracker.Desktop.ViewModels.Assistant;

/// <summary>
/// The assistant panel beside every page: one conversation with Claude Code for the application run, which goes on
/// while the panel is closed.
/// </summary>
public sealed class AssistantPanelViewModel : ObservableObject
{
    private readonly AssistantTurnRunner _turns;
    private readonly IAssistantConversation _conversation;
    private readonly UiSettings _settings;
    private readonly ChatTranscript _chat;
    private CancellationTokenSource? _turnCancellation;
    private Task? _turn;

    public AssistantPanelViewModel(AssistantTurnRunner turns, IAssistantConversation conversation, UiSettings settings, UiTimerFactory timers)
    {
        _turns = turns;
        _conversation = conversation;
        _settings = settings;
        _chat = new ChatTranscript(OnAnswerAsync, () => !IsBusy, timers);
        FileAccess = settings.Current.Assistant.FileAccess;
        StatusText = AssistantText.DescribeSignIn(settings.Current.Assistant);
        settings.Changed += OnSettingsChanged;

        SendCommand = new AsyncRelayCommand(OnSendAsync, CanSend);
        StopCommand = new RelayCommand(OnStop, () => IsBusy);
        NewConversationCommand = new AsyncRelayCommand(OnNewConversationAsync);
        UseSuggestionCommand = new RelayCommand<string>(OnUseSuggestion);
        ToggleCommand = new RelayCommand(() => IsOpen = !IsOpen);
        CloseCommand = new RelayCommand(() => IsOpen = false);
        _chat.PropertyChanged += OnChatChanged;
        Messages.CollectionChanged += OnMessagesChanged;
    }

    /// <summary>Whether the panel is shown; it starts closed. Opening it asks the view to focus the input box.</summary>
    public bool IsOpen
    {
        get;
        set
        {
            if (SetProperty(ref field, value) && value)
            {
                InputFocusRequested?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    public ObservableCollection<ChatMessageViewModel> Messages => _chat.Messages;

    public string InputText
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                // The user started their own message: Enter must no longer send the suggestion they set aside.
                if (!string.IsNullOrEmpty(value))
                {
                    SuggestedPrompt = null;
                }

                SendCommand.NotifyCanExecuteChanged();
            }
        }
    } = string.Empty;

    /// <summary>
    /// A prompt offered by another page, shown as the message box's placeholder: sending with an empty box
    /// sends it, typing dismisses it. <see langword="null"/> when none is offered.
    /// </summary>
    public string? SuggestedPrompt
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(InputPlaceholder));
                SendCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public bool IsBusy
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                SendCommand.NotifyCanExecuteChanged();
                StopCommand.NotifyCanExecuteChanged();
                _chat.RefreshQuestions();
            }
        }
    }

    public bool IsEmpty => Messages.Count == 0;

    /// <summary>The message box's hint: the suggested prompt when one is offered, else an invitation to answer while a question card is open.</summary>
    public string InputPlaceholder => SuggestedPrompt ?? (_chat.HasOpenQuestion ? AssistantText.AnswerPlaceholder : AssistantText.DefaultPlaceholder);

    /// <summary>Before the first message, the account the assistant will use; then the model and the account of the last answer.</summary>
    public string StatusText { get; private set => SetProperty(ref field, value); }

    /// <summary>The file access level of the next message, as saved in Settings.</summary>
    public AssistantFileAccess FileAccess
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(FileAccessBadge));
                OnPropertyChanged(nameof(HasFileAccessBadge));
                OnPropertyChanged(nameof(IsUnlimitedFileAccess));
            }
        }
    }

    /// <summary>A reminder in the header when the assistant can work with files; <see langword="null"/> when it cannot.</summary>
    public string? FileAccessBadge => FileAccess switch
    {
        AssistantFileAccess.AppDirectory => "File access: app folder",
        AssistantFileAccess.Unlimited => "File access: unlimited",
        _ => null,
    };

    public bool HasFileAccessBadge => FileAccessBadge is not null;

    public bool IsUnlimitedFileAccess => FileAccess == AssistantFileAccess.Unlimited;

    public AsyncRelayCommand SendCommand { get; }

    public RelayCommand StopCommand { get; }

    public AsyncRelayCommand NewConversationCommand { get; }

    public RelayCommand<string> UseSuggestionCommand { get; }

    /// <summary>Opens or closes the panel (the window's strip button and Ctrl+Shift+A).</summary>
    public RelayCommand ToggleCommand { get; }

    public RelayCommand CloseCommand { get; }

    /// <summary>The panel opened, or a draft or a suggestion was offered: the view focuses the input box, caret at the end.</summary>
    public event EventHandler? InputFocusRequested;

    /// <summary>
    /// Opens the panel beside the current page (used by other pages); <paramref name="suggestedPrompt"/>, when given, becomes
    /// the input box's suggestion (<see cref="RequestSuggestion"/>).
    /// </summary>
    public void Open(string? suggestedPrompt = null)
    {
        if (suggestedPrompt is not null)
        {
            RequestSuggestion(suggestedPrompt);
        }

        IsOpen = true;
    }

    /// <summary>Puts a prompt in the input box for the user to complete or send (the empty-state suggestions).</summary>
    public void RequestDraft(string text)
    {
        InputText = text;
        InputFocusRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Offers <paramref name="text"/> as the input box's placeholder, over an empty box (through <see cref="Open"/>):
    /// the user sends it as is or simply types their own message.
    /// </summary>
    public void RequestSuggestion(string text)
    {
        InputText = string.Empty;
        SuggestedPrompt = string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        InputFocusRequested?.Invoke(this, EventArgs.Empty);
    }

    private bool CanSend() => !IsBusy && (!string.IsNullOrWhiteSpace(InputText) || SuggestedPrompt is not null);

    private async Task OnSendAsync()
    {
        string text = InputText.Trim();
        if (text.Length == 0)
        {
            text = SuggestedPrompt ?? string.Empty;
        }

        if (text.Length == 0 || IsBusy)
        {
            return;
        }

        InputText = string.Empty;
        await SendTextAsync(text);
    }

    /// <summary>Sends the chosen options of a question card as the user's answer.</summary>
    private async Task OnAnswerAsync(QuestionViewModel question, IReadOnlyList<QuestionOptionViewModel> chosen)
    {
        if (IsBusy || !question.IsOpen || chosen.Count == 0)
        {
            return;
        }

        await SendTextAsync(string.Join(", ", chosen.Select(option => option.Label)), question, chosen);
    }

    /// <summary>Starts a turn; every turn goes through here, so a new conversation can wait for the running one.</summary>
    private Task SendTextAsync(string text, QuestionViewModel? answered = null, IReadOnlyList<QuestionOptionViewModel>? chosen = null)
    {
        _chat.CloseQuestions(answered, chosen);

        // Any message also dismisses the suggestion, whether it was the one sent or not.
        SuggestedPrompt = null;
        Task turn = RunTurnAsync(text);
        _turn = turn;
        return turn;
    }

    private async Task RunTurnAsync(string text)
    {
        using CancellationTokenSource cancellation = new();
        _turnCancellation = cancellation;
        IsBusy = true;
        try
        {
            await _turns.RunAsync(text, _chat, cancellation.Token);
        }
        finally
        {
            _turnCancellation = null;
            IsBusy = false;
        }
    }

    private void OnStop() => _turnCancellation?.Cancel();

    private async Task OnNewConversationAsync()
    {
        _turnCancellation?.Cancel();
        if (_turn is { IsCompleted: false } running)
        {
            // Let the turn wind down first, so it cannot mark the new session as started.
            await running;
        }

        _chat.Clear();
        SuggestedPrompt = null;
        _conversation.Reset();
    }

    private void OnUseSuggestion(string? suggestion) => RequestDraft(suggestion ?? string.Empty);

    private void UpdateStatus()
        => StatusText = _chat.Usage is { Model: { } model } usage
            ? AssistantText.DescribeLastTurn(model, usage.UsedApiKey == true, usage.FiveHourUtilization)
            : AssistantText.DescribeSignIn(_settings.Current.Assistant);

    private void OnChatChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(ChatTranscript.Usage):
                UpdateStatus();
                break;
            case nameof(ChatTranscript.HasOpenQuestion):
                OnPropertyChanged(nameof(InputPlaceholder));
                break;
        }
    }

    private void OnMessagesChanged(object? sender, NotifyCollectionChangedEventArgs e) => OnPropertyChanged(nameof(IsEmpty));

    private void OnSettingsChanged(object? sender, EventArgs e)
    {
        AssistantSettings assistant = _settings.Current.Assistant;
        FileAccess = assistant.FileAccess;
        if (_chat.Usage.UsedApiKey is { } usedApiKey && usedApiKey != (assistant.Authentication == AssistantAuthentication.ApiKey))
        {
            // The next message is billed to another account: the last answer's model and limits say nothing of it.
            _chat.Usage = new AssistantUsage();
        }

        UpdateStatus();
    }
}
