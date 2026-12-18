using System;
using System.ComponentModel;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Exchange;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Desktop.Presentation;
using Enigma.WorkTracker.Desktop.ViewModels.Exchange;
using Enigma.WorkTracker.Desktop.Views.Exchange;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>Default <see cref="IWorkspaceExchanger"/>: the tree in the window's dialog, then the file picker.</summary>
public sealed class WorkspaceExchanger : IWorkspaceExchanger
{
    private static readonly FilePickerFileType ExportFileType = new("Enigma Work Tracker export") { Patterns = ["*." + ExchangeFormat.FileExtension] };

    private readonly IWorkspaceExchangeService _exchange;
    private readonly IContentDialogService _dialogs;
    private readonly IFileDialogService _files;
    private readonly IUserFeedback _feedback;

    public WorkspaceExchanger(IWorkspaceExchangeService exchange, IContentDialogService dialogs, IFileDialogService files, IUserFeedback feedback)
    {
        _exchange = exchange;
        _dialogs = dialogs;
        _files = files;
        _feedback = feedback;
    }

    public async Task ExportAsync()
    {
        try
        {
            WorkspaceData workspace = await _exchange.ReadWorkspaceAsync();
            if (workspace.Count == 0)
            {
                _feedback.Info("There is nothing to export.");
                return;
            }

            ExchangeTree tree = ExchangeTree.Build(workspace);
            ExchangeDialogViewModel form = new(tree);
            ExchangeDialogView view = new() { DataContext = form };

            // A cancelled picker shows the dialog again, the selection kept.
            while (true)
            {
                if (await ShowAsync(form, view, "Export", "Export") != DialogResult.Primary)
                {
                    return;
                }

                string? path = await _files.ShowSaveFileDialogAsync(
                    title: "Export to",
                    suggestedFileName: $"enigma-work-tracker-{DateTime.Today:yyyy-MM-dd}",
                    defaultExtension: ExchangeFormat.FileExtension,
                    fileTypeChoices: [ExportFileType]);
                if (path is null)
                {
                    continue;
                }

                await _exchange.ExportAsync(path, tree.Selected());
                _feedback.Success($"Exported {ExchangeText.Describe(tree.CountSelected())} to {Path.GetFileName(path)}.");
                return;
            }
        }
        catch (Exception exception) when (exception is ExchangeFileException or DomainValidationException or StorageException)
        {
            _feedback.Error($"The export failed: {exception.Message}", exception);
        }
    }

    /// <summary>The dialog closes on its primary button whatever happens next, so each attempt shows it again.</summary>
    private async Task<DialogResult> ShowAsync(ExchangeDialogViewModel form, ExchangeDialogView view, string title, string primaryButtonText)
    {
        ContentDialog? host = null;

        void OnFormChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (host is not null && e.PropertyName == nameof(ExchangeDialogViewModel.HasSelection))
            {
                host.IsPrimaryButtonEnabled = form.HasSelection;
            }
        }

        form.PropertyChanged += OnFormChanged;
        try
        {
            return await _dialogs.ShowAsync(dialog =>
            {
                host = dialog;
                dialog.Title = title;
                dialog.Content = view;
                dialog.PrimaryButtonText = primaryButtonText;
                dialog.CloseButtonText = "Cancel";
                dialog.DefaultButton = DefaultButton.Primary;
                dialog.IsPrimaryButtonEnabled = form.HasSelection;
            });
        }
        finally
        {
            form.PropertyChanged -= OnFormChanged;
        }
    }
}
