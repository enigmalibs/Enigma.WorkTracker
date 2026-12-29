using System.ComponentModel;

namespace Enigma.WorkTracker.Desktop.ViewModels;

/// <summary>The form of an editor page: every property is a value the user edits, except those declared here.</summary>
public interface IEditorForm : INotifyPropertyChanged
{
    /// <summary>Whether the values can be saved.</summary>
    bool IsValid { get; }

    /// <summary>Why the service refused the last save; <see langword="null"/> when it did not.</summary>
    string? Error { get; set; }

    bool HasError { get; }
}
