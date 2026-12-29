using System.Threading.Tasks;
using System.Threading;
using Avalonia.Controls;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Desktop.ViewModels.Dialogs;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>Default <see cref="IAboutDialogService"/>: the About view in the window's content dialog.</summary>
public sealed class AboutDialogService : IAboutDialogService
{
    private readonly IContentDialogService _dialogs;
    private readonly IDialogViewFactory _views;

    public AboutDialogService(IContentDialogService dialogs, IDialogViewFactory views)
    {
        _dialogs = dialogs;
        _views = views;
    }

    public async Task ShowAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Control view = _views.Create(new AboutViewModel());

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
