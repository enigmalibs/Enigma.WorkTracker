using CommunityToolkit.Mvvm.Input;

namespace Enigma.WorkTracker.Desktop.ViewModels.Pages;

/// <summary>What every editor page has whatever it edits: the title, the way out, and the form. Its header is drawn over it.</summary>
public interface IEditorPage
{
    string PageTitle { get; }

    /// <summary>The label of the save button.</summary>
    string SaveText { get; }

    /// <summary>Whether the item is stored already, so that it can be deleted.</summary>
    bool IsExisting { get; }

    AsyncRelayCommand SaveCommand { get; }

    RelayCommand CancelCommand { get; }

    AsyncRelayCommand DeleteCommand { get; }

    IEditorForm Form { get; }
}
