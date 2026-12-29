using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Enigma.WorkTracker.Desktop.ViewModels.Assistant;

public enum ChatRole
{
    User,
    Assistant,
    Notice,
}

/// <summary>One message of the chat: the user's, the assistant's (streamed), or a notice from the app.</summary>
public sealed class ChatMessageViewModel : ObservableObject
{
    public ChatMessageViewModel(ChatRole role, string text = "")
    {
        Role = role;
        Text = text;
    }

    public ChatRole Role { get; }

    public bool IsUser => Role == ChatRole.User;

    public bool IsAssistant => Role == ChatRole.Assistant;

    public bool IsNotice => Role == ChatRole.Notice;

    public string Text
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(HasText));
                OnPropertyChanged(nameof(Markdown));
                OnPropertyChanged(nameof(IsThinking));
            }
        }
    }

    public bool HasText => Text.Length > 0;

    /// <summary>Waiting for the first words of the answer.</summary>
    public bool IsThinking => IsStreaming && !HasText;

    /// <summary>Whether the answer is still arriving: shown as plain text until it is complete.</summary>
    public bool IsStreaming
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(ShowsMarkdown));
                OnPropertyChanged(nameof(Markdown));
                OnPropertyChanged(nameof(ShowsPlainText));
                OnPropertyChanged(nameof(IsThinking));
            }
        }
    }

    public bool IsError
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(ShowsMarkdown));
                OnPropertyChanged(nameof(Markdown));
                OnPropertyChanged(nameof(ShowsPlainText));
            }
        }
    }

    /// <summary>A finished, successful assistant answer is rendered as markdown.</summary>
    public bool ShowsMarkdown => IsAssistant && !IsStreaming && !IsError;

    /// <summary>The text for the markdown view; empty while it is hidden, which spares it an answer still growing.</summary>
    public string Markdown => ShowsMarkdown ? Text : string.Empty;

    public bool ShowsPlainText => IsAssistant && !ShowsMarkdown;

    public ObservableCollection<ToolActivityViewModel> Activities { get; } = [];

    /// <summary>The question the assistant asked in this answer, shown as a card with options.</summary>
    public QuestionViewModel? Question
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(HasQuestion));
            }
        }
    }

    public bool HasQuestion => Question is not null;

    /// <summary>Marks the tool calls still running as stopped when the answer ends without their result.</summary>
    public void FinishActivities()
    {
        foreach (ToolActivityViewModel activity in Activities.Where(activity => activity.IsRunning))
        {
            activity.Complete(isError: true);
        }
    }
}
