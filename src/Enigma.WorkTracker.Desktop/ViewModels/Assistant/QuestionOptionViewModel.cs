using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Enigma.WorkTracker.Desktop.ViewModels.Assistant;

/// <summary>One option of a <see cref="QuestionViewModel"/>.</summary>
public sealed class QuestionOptionViewModel : ObservableObject
{
    private readonly QuestionViewModel _question;

    public QuestionOptionViewModel(QuestionViewModel question, string label, string? description)
    {
        _question = question;
        Label = label;
        Description = description;
        ChooseCommand = new AsyncRelayCommand(() => _question.ChooseAsync(this), () => !_question.MultiSelect && _question.CanAnswer);
    }

    public string Label { get; }

    public string? Description { get; }

    public bool HasDescription => !string.IsNullOrEmpty(Description);

    /// <summary>Ticked, in a multiple-choice question that is still open.</summary>
    public bool IsSelected
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                _question.OnSelectionChanged();
            }
        }
    }

    /// <summary>Part of the answer the user gave.</summary>
    public bool IsChosen { get; internal set => SetProperty(ref field, value); }

    public bool IsQuestionOpen => _question.IsOpen;

    /// <summary>Answers a single-choice question with this option.</summary>
    public AsyncRelayCommand ChooseCommand { get; }

    internal void OnQuestionClosed() => OnPropertyChanged(nameof(IsQuestionOpen));
}
