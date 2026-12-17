using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Enigma.WorkTracker.Desktop.ViewModels.Tasks;

/// <summary>A much-used tag offered under the tags box: a click adds it to the text, or removes it.</summary>
public sealed class TagSuggestionViewModel : ObservableObject
{
    public TagSuggestionViewModel(string tag, Action<string> toggle)
    {
        ArgumentNullException.ThrowIfNull(toggle);
        Tag = tag;
        ToggleCommand = new RelayCommand(() => toggle(Tag));
    }

    public string Tag { get; }

    /// <summary>The tag is in the text box.</summary>
    public bool IsChosen { get; set => SetProperty(ref field, value); }

    public string AutomationName => $"Tag {Tag}";

    public RelayCommand ToggleCommand { get; }
}
