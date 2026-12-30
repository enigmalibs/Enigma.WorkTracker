using System.ComponentModel;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>The ViewModel of a form that <see cref="IFormDialogService"/> shows. Any property change has <see cref="CanSubmit"/> read again.</summary>
public interface IDialogForm : INotifyPropertyChanged
{
    /// <summary>Whether the dialog's primary button is enabled.</summary>
    bool CanSubmit { get; }

    /// <summary>Why the last attempt was refused; shown when the dialog opens again.</summary>
    string? Error { get; set; }
}
