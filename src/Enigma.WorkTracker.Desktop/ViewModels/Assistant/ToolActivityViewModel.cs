using CommunityToolkit.Mvvm.ComponentModel;
using Enigma.WorkTracker.Desktop.Presentation;

namespace Enigma.WorkTracker.Desktop.ViewModels.Assistant;

/// <summary>One tool call of an assistant answer.</summary>
public sealed class ToolActivityViewModel : ObservableObject
{
    private readonly string _doneLabel;

    public ToolActivityViewModel(string toolUseId, string toolName)
    {
        ToolUseId = toolUseId;
        (Label, _doneLabel) = ToolActivityText.For(toolName);
    }

    public string ToolUseId { get; }

    public string Label { get; private set => SetProperty(ref field, value); }

    public bool IsRunning { get; private set => SetProperty(ref field, value); } = true;

    public bool IsError { get; private set => SetProperty(ref field, value); }

    public bool IsDone => !IsRunning && !IsError;

    /// <summary>The call returned; <paramref name="isError"/> when the tool reported a problem.</summary>
    public void Complete(bool isError)
    {
        if (!IsRunning)
        {
            return;
        }

        Label = _doneLabel;
        IsError = isError;
        IsRunning = false;
        OnPropertyChanged(nameof(IsDone));
    }
}
