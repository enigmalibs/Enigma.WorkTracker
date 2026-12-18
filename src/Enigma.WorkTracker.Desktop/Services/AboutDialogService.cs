using System.Threading.Tasks;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Desktop.ViewModels.Dialogs;
using Enigma.WorkTracker.Desktop.Views.Dialogs;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>Default <see cref="IAboutDialogService"/>: the About view in the window's content dialog.</summary>
public sealed class AboutDialogService : IAboutDialogService
{
    private readonly IContentDialogService _dialogs;

    public AboutDialogService(IContentDialogService dialogs)
    {
        _dialogs = dialogs;
    }

    public async Task ShowAsync()
    {
        AboutView view = new() { DataContext = new AboutViewModel() };

        await _dialogs.ShowAsync(dialog =>
        {
            // No title and no icon: the card draws them as a column beside the content, and the view already shows
            // the application's icon and name above everything else.
            dialog.Title = null;
            dialog.Content = view;

            // One button, and it only dismisses: the dialog asks nothing.
            dialog.CloseButtonText = "Close";
            dialog.DefaultButton = DefaultButton.Close;
        });
    }
}
