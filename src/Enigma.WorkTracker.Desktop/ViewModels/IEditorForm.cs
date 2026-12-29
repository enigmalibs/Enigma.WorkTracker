using System.Collections.Generic;
using System.ComponentModel;
using Enigma.WorkTracker.Desktop.Presentation;

namespace Enigma.WorkTracker.Desktop.ViewModels;

/// <summary>
/// The form of an editor page. Every property that changes is a value the user edits, except <see cref="IsValid"/>,
/// <see cref="Error"/> and <see cref="HasError"/>.
/// </summary>
public interface IEditorForm : INotifyPropertyChanged
{
    string Title { get; set; }

    /// <summary>The kinds to choose from.</summary>
    IReadOnlyList<KindOption> Kinds { get; }

    KindOption? SelectedKind { get; set; }

    /// <summary>Whether the values can be saved.</summary>
    bool IsValid { get; }

    /// <summary>Why the service refused the last save; <see langword="null"/> when it did not.</summary>
    string? Error { get; set; }

    bool HasError { get; }
}
