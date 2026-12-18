using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.WorkTracker.Assistant;
using Enigma.WorkTracker.Assistant.Cli;
using Enigma.WorkTracker.Core.Diagnostics;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Desktop.Services;

namespace Enigma.WorkTracker.Desktop.ViewModels.Assistant;

/// <summary>
/// The assistant panel beside every page: one conversation with Claude Code for the application run, which goes on
/// while the panel is closed.
/// </summary>
public sealed class AssistantPanelViewModel : ObservableObject
{
    internal const string NoDataNotice = $"The assistant cannot reach your {ProductInformation.DisplayName} data right now; it can only chat.";
    internal const string LimitReachedNotice = "Your Claude subscription's usage limit is reached. The assistant can answer again once it resets.";
    internal const string LimitCloseNotice = "Your Claude subscription's usage limit is close.";
    internal const string StoppedNotice = "Stopped.";
    internal const string DefaultPlaceholder = "Ask about your projects, tasks and follow-ups…";
    internal const string AnswerPlaceholder = "Click an option above, or type your own answer…";
    private const string DefaultStatus = "Uses your Claude Code subscription.";

    private readonly IAssistantConversation _conversation;
    private readonly IUserFeedback _feedback;
    private readonly IAppSettingsStore _settings;
    private readonly IAssistantAppContext _appContext;
    private CancellationTokenSource? _turnCancellation;
    private Task? _turn;
    private string? _model;
    private double? _fiveHourUtilization;

    public AssistantPanelViewModel(IAssistantConversation conversation, IUserFeedback feedback, IAppSettingsStore settings, IAssistantAppContext appContext)
    {
        _conversation = conversation;
        _feedback = feedback;
        _settings = settings;
        _appContext = appContext;
        FileAccess = settings.Current.Assistant.FileAccess;
        settings.Changed += OnSettingsChanged;

        SendCommand = new AsyncRelayCommand(OnSendAsync, CanSend);
        StopCommand = new RelayCommand(OnStop, () => IsBusy);
        NewConversationCommand = new AsyncRelayCommand(OnNewConversationAsync);
        UseSuggestionCommand = new RelayCommand<string>(OnUseSuggestion);
        ToggleCommand = new RelayCommand(() => IsOpen = !IsOpen);
        CloseCommand = new RelayCommand(() => IsOpen = false);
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

    public ObservableCollection<ChatMessageViewModel> Messages { get; } = [];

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
                foreach (QuestionViewModel question in OpenQuestions())
                {
                    question.RefreshCommands();
                }
            }
        }
    }

    public bool IsEmpty => Messages.Count == 0;

    /// <summary>The message box's hint: the suggested prompt when one is offered, else an invitation to answer while a question card is open.</summary>
    public string InputPlaceholder => SuggestedPrompt ?? (OpenQuestions().Any() ? AnswerPlaceholder : DefaultPlaceholder);

    public string StatusText { get; private set => SetProperty(ref field, value); } = DefaultStatus;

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
        Task turn = RunTurnAsync(text, answered, chosen);
        _turn = turn;
        return turn;
    }

    private async Task RunTurnAsync(string text, QuestionViewModel? answered, IReadOnlyList<QuestionOptionViewModel>? chosen)
    {
        // Any message answers the open questions: the clicked one keeps its choice, the others just close.
        foreach (QuestionViewModel question in OpenQuestions().ToList())
        {
            question.Close(ReferenceEquals(question, answered) ? chosen : null);
        }

        // Any message also dismisses the suggestion, whether it was the one sent or not.
        SuggestedPrompt = null;
        OnPropertyChanged(nameof(InputPlaceholder));
        Messages.Add(new ChatMessageViewModel(ChatRole.User, text));
        ChatMessageViewModel reply = new(ChatRole.Assistant) { IsStreaming = true };
        Messages.Add(reply);

        using CancellationTokenSource cancellation = new();
        _turnCancellation = cancellation;
        IsBusy = true;
        bool streamedText = false;
        bool limitNoticeShown = false;
        try
        {
            await foreach (AssistantEvent assistantEvent in _conversation.SendAsync(text, _appContext.Describe(), cancellation.Token))
            {
                switch (assistantEvent)
                {
                    case SessionInitialized init:
                        _model = init.Model;
                        UpdateStatus();
                        if (!init.McpServers.Any(server => server.Name == ClaudeCliArguments.McpServerName && server.Status == "connected"))
                        {
                            AddNoticeBefore(reply, NoDataNotice);
                        }

                        break;

                    case TextDelta delta:
                        reply.Append(delta.Text);
                        streamedText = true;
                        break;

                    case ToolCallStarted started:
                        reply.Activities.Add(new ToolActivityViewModel(started.ToolUseId, started.ToolName));
                        break;

                    case ToolCallCompleted completed:
                        reply.Activities.FirstOrDefault(activity => activity.ToolUseId == completed.ToolUseId)?.Complete(completed.IsError);
                        break;

                    case QuestionAsked asked:
                        reply.Question = new QuestionViewModel(asked, OnAnswerAsync, () => !IsBusy);
                        OnPropertyChanged(nameof(InputPlaceholder));
                        break;

                    case RateLimitUpdated limit:
                        _fiveHourUtilization = limit.FiveHourUtilization ?? _fiveHourUtilization;
                        UpdateStatus();
                        if (!limitNoticeShown && limit.Status is { } status && status != "allowed")
                        {
                            limitNoticeShown = true;
                            AddNoticeBefore(reply, status == "rejected" ? LimitReachedNotice : LimitCloseNotice);
                        }

                        break;

                    case TurnCompleted done:
                        if (!streamedText && done.ResultText.Length > 0)
                        {
                            reply.Text = done.ResultText;
                        }

                        if (done.IsError)
                        {
                            reply.IsError = true;
                            if (!reply.HasText)
                            {
                                reply.Text = "The assistant could not finish this answer.";
                            }
                        }

                        break;

                    case TurnFailed failed:
                        reply.Text = failed.Message;
                        reply.IsError = true;
                        break;
                }
            }
        }
        catch (OperationCanceledException)
        {
            // A new conversation cleared the messages: nothing left to annotate.
            if (Messages.Contains(reply))
            {
                Messages.Add(new ChatMessageViewModel(ChatRole.Notice, StoppedNotice));
            }
        }
        catch (Exception exception)
        {
            reply.Text = "The assistant failed: " + exception.Message;
            reply.IsError = true;
            _feedback.Error("The assistant failed.", exception);
        }
        finally
        {
            reply.FinishActivities();
            reply.IsStreaming = false;
            if (!reply.HasText && !reply.IsError && reply.Activities.Count == 0 && reply.Question is null)
            {
                Messages.Remove(reply);
            }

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

        Messages.Clear();
        SuggestedPrompt = null;
        OnPropertyChanged(nameof(InputPlaceholder));
        _conversation.Reset();
        _model = null;
        _fiveHourUtilization = null;
        UpdateStatus();
    }

    private void OnUseSuggestion(string? suggestion) => RequestDraft(suggestion ?? string.Empty);

    private void AddNoticeBefore(ChatMessageViewModel reply, string text)
    {
        int index = Messages.IndexOf(reply);
        Messages.Insert(index < 0 ? Messages.Count : index, new ChatMessageViewModel(ChatRole.Notice, text));
    }

    private void UpdateStatus()
    {
        if (_model is null)
        {
            StatusText = DefaultStatus;
            return;
        }

        StatusText = _fiveHourUtilization is { } used
            ? string.Create(CultureInfo.InvariantCulture, $"{_model} · 5-hour limit: {Math.Round(used * 100):0} % used")
            : _model;
    }

    private void OnMessagesChanged(object? sender, NotifyCollectionChangedEventArgs e) => OnPropertyChanged(nameof(IsEmpty));

    private IEnumerable<QuestionViewModel> OpenQuestions()
        => Messages.Select(message => message.Question).OfType<QuestionViewModel>().Where(question => question.IsOpen);

    // The store raises Changed on the thread that saved.
    private void OnSettingsChanged(object? sender, EventArgs e)
        => Dispatcher.UIThread.Post(() => FileAccess = _settings.Current.Assistant.FileAccess);
}
