using System;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Threading;
using Avalonia.Controls;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Core.Domain;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>Default <see cref="IFormDialogService"/> over the window's <see cref="ContentDialog"/>.</summary>
public sealed class FormDialogService : IFormDialogService
{
    private readonly IContentDialogService _dialogs;
    private readonly IDialogViewFactory _views;

    public FormDialogService(IContentDialogService dialogs, IDialogViewFactory views)
    {
        _dialogs = dialogs;
        _views = views;
    }

    public async Task<bool> ShowAsync(IDialogForm form, string title, string submitText, Func<Task<bool>> submit, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(form);
        ArgumentNullException.ThrowIfNull(submit);

        // The dialog closes on its primary button whatever happens next, so each attempt shows it again: the same
        // view, which keeps what the user expanded or scrolled to.
        cancellationToken.ThrowIfCancellationRequested();
        Control view = _views.Create(form);
        while (await ShowOnceAsync(form, view, title, submitText) == DialogResult.Primary)
        {
            try
            {
                if (await submit())
                {
                    return true;
                }
            }
            catch (DomainValidationException exception)
            {
                form.Error = string.Join(Environment.NewLine, exception.Errors);
            }

            cancellationToken.ThrowIfCancellationRequested();
        }

        return false;
    }

    private async Task<DialogResult> ShowOnceAsync(IDialogForm form, Control view, string title, string submitText)
    {
        ContentDialog? host = null;

        void OnFormChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (host is not null)
            {
                host.IsPrimaryButtonEnabled = form.CanSubmit;
            }
        }

        form.PropertyChanged += OnFormChanged;
        try
        {
            // Only the content and the buttons are configured: the size bounds are set once on the host.
            return await _dialogs.ShowAsync(dialog =>
            {
                host = dialog;
                dialog.Title = title;
                dialog.Content = view;
                dialog.PrimaryButtonText = submitText;
                dialog.CloseButtonText = "Cancel";
                dialog.DefaultButton = DefaultButton.Primary;
                dialog.IsPrimaryButtonEnabled = form.CanSubmit;
            });
        }
        finally
        {
            form.PropertyChanged -= OnFormChanged;
        }
    }
}
