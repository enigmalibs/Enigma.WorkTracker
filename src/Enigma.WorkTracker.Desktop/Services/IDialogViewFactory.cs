using Avalonia.Controls;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>Makes the view a dialog shows for a ViewModel.</summary>
public interface IDialogViewFactory
{
    /// <summary>A new view bound to <paramref name="viewModel"/>.</summary>
    Control Create(object viewModel);
}
