using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.WorkTracker.Assistant;

namespace Enigma.WorkTracker.Desktop.ViewModels.Assistant;

/// <summary>
/// A question the assistant asked, shown as a card with options. Clicking an option (or, for multiple choice,
/// pressing Send) hands the chosen options to the page, which sends them as the user's answer. The card closes
/// once the user sends any message.
/// </summary>
public sealed class QuestionViewModel : ObservableObject
{
    private readonly Func<QuestionViewModel, IReadOnlyList<QuestionOptionViewModel>, Task> _answer;
    private readonly Func<bool> _canAnswer;

    /// <param name="answer">Sends the chosen options; called only while the card is open.</param>
    /// <param name="canAnswer">Whether the page can send now (no turn is running).</param>
    public QuestionViewModel(QuestionAsked question, Func<QuestionViewModel, IReadOnlyList<QuestionOptionViewModel>, Task> answer, Func<bool> canAnswer)
    {
        ArgumentNullException.ThrowIfNull(question);
        _answer = answer;
        _canAnswer = canAnswer;

        Text = question.Question;
        MultiSelect = question.MultiSelect;
        Options = [.. question.Options.Select(option => new QuestionOptionViewModel(this, option.Label, option.Description))];
        SubmitCommand = new AsyncRelayCommand(OnSubmitAsync, CanSubmit);
    }

    public string Text { get; }

    public bool MultiSelect { get; }

    public bool IsSingleSelect => !MultiSelect;

    public IReadOnlyList<QuestionOptionViewModel> Options { get; }

    /// <summary>Whether the question still waits for an answer.</summary>
    public bool IsOpen { get; private set => SetProperty(ref field, value); } = true;

    public bool HasSelection => Options.Any(option => option.IsSelected);

    /// <summary>Sends the selected options of a multiple-choice question.</summary>
    public AsyncRelayCommand SubmitCommand { get; }

    internal bool CanAnswer => IsOpen && _canAnswer();

    /// <summary>Closes the card; <paramref name="chosen"/> are marked as the answer given.</summary>
    public void Close(IEnumerable<QuestionOptionViewModel>? chosen = null)
    {
        foreach (QuestionOptionViewModel option in chosen ?? [])
        {
            option.IsChosen = true;
        }

        IsOpen = false;
        foreach (QuestionOptionViewModel option in Options)
        {
            option.OnQuestionClosed();
        }

        RefreshCommands();
    }

    /// <summary>Re-evaluates the commands, after the page started or finished a turn.</summary>
    public void RefreshCommands()
    {
        SubmitCommand.NotifyCanExecuteChanged();
        foreach (QuestionOptionViewModel option in Options)
        {
            option.ChooseCommand.NotifyCanExecuteChanged();
        }
    }

    internal Task ChooseAsync(QuestionOptionViewModel option) => _answer(this, [option]);

    internal void OnSelectionChanged()
    {
        OnPropertyChanged(nameof(HasSelection));
        SubmitCommand.NotifyCanExecuteChanged();
    }

    private bool CanSubmit() => MultiSelect && CanAnswer && HasSelection;

    private Task OnSubmitAsync() => _answer(this, [.. Options.Where(option => option.IsSelected)]);
}
