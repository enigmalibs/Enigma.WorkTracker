using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using Enigma.WorkTracker.Assistant;
using Enigma.WorkTracker.Desktop.Services;

namespace Enigma.WorkTracker.Desktop.ViewModels.Assistant;

/// <summary>
/// One conversation as the panel shows it: its messages, the questions among them that wait for an answer, and what
/// the last turn reported. <see cref="AssistantTurnRunner"/> writes the turns into it.
/// </summary>
public sealed class ChatTranscript : ObservableObject
{
    private readonly Func<QuestionViewModel, IReadOnlyList<QuestionOptionViewModel>, Task> _answer;
    private readonly Func<bool> _canAnswer;
    private readonly UiTimerFactory _timers;

    /// <param name="answer">Sends the options chosen on a question card.</param>
    /// <param name="canAnswer">Whether a message can be sent now (no turn is running).</param>
    /// <param name="timers">Times the updates of an answer that arrives.</param>
    public ChatTranscript(Func<QuestionViewModel, IReadOnlyList<QuestionOptionViewModel>, Task> answer, Func<bool> canAnswer, UiTimerFactory timers)
    {
        _answer = answer;
        _canAnswer = canAnswer;
        _timers = timers;
    }

    public ObservableCollection<ChatMessageViewModel> Messages { get; } = [];

    public AssistantUsage Usage { get; set => SetProperty(ref field, value); } = new();

    /// <summary>Whether a question still waits for an answer.</summary>
    public bool HasOpenQuestion => OpenQuestions().Any();

    /// <summary>Adds the assistant's next answer, still empty; its text is written through the result.</summary>
    public StreamedText Write(ChatMessageViewModel reply)
    {
        Messages.Add(reply);
        return new StreamedText(reply, _timers);
    }

    /// <summary>Shows a question of the assistant under its answer.</summary>
    public void Ask(ChatMessageViewModel reply, QuestionAsked question)
    {
        ArgumentNullException.ThrowIfNull(reply);
        reply.Question = new QuestionViewModel(question, _answer, _canAnswer);
        OnPropertyChanged(nameof(HasOpenQuestion));
    }

    /// <summary>
    /// Closes the open questions, as any message does: <paramref name="answered"/> keeps its choice, the others just
    /// close.
    /// </summary>
    public void CloseQuestions(QuestionViewModel? answered = null, IReadOnlyList<QuestionOptionViewModel>? chosen = null)
    {
        foreach (QuestionViewModel question in OpenQuestions().ToList())
        {
            question.Close(ReferenceEquals(question, answered) ? chosen : null);
        }

        OnPropertyChanged(nameof(HasOpenQuestion));
    }

    /// <summary>Re-evaluates the open questions' commands, after a turn started or finished.</summary>
    public void RefreshQuestions()
    {
        foreach (QuestionViewModel question in OpenQuestions())
        {
            question.RefreshCommands();
        }
    }

    /// <summary>Starts over, for a new conversation.</summary>
    public void Clear()
    {
        Messages.Clear();
        Usage = new AssistantUsage();
        OnPropertyChanged(nameof(HasOpenQuestion));
    }

    private IEnumerable<QuestionViewModel> OpenQuestions()
        => Messages.Select(message => message.Question).OfType<QuestionViewModel>().Where(question => question.IsOpen);
}
