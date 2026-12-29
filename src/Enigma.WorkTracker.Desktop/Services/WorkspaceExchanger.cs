using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Exchange;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Desktop.Presentation;
using Enigma.WorkTracker.Desktop.ViewModels.Exchange;
using Enigma.WorkTracker.Desktop.Views.Exchange;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>
/// Default <see cref="IWorkspaceExchanger"/>: an export shows the tree in the window's dialog, then the file
/// picker; an import shows the picker, then the tree of the file's content.
/// </summary>
public sealed class WorkspaceExchanger : IWorkspaceExchanger
{
    private static readonly FilePickerFileType ExportFileType = new("Enigma Work Tracker export") { Patterns = ["*." + ExchangeFormat.FileExtension] };

    private readonly IWorkspaceExchangeService _exchange;
    private readonly IFormDialogService _dialogs;
    private readonly IFileDialogService _files;
    private readonly IUserFeedback _feedback;

    public WorkspaceExchanger(IWorkspaceExchangeService exchange, IFormDialogService dialogs, IFileDialogService files, IUserFeedback feedback)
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

            await _dialogs.ShowAsync(form, view, "Export", "Export", () => ExportSelectedAsync(tree));
        }
        catch (Exception exception) when (exception is ExchangeFileException or StorageException)
        {
            ShowExportFailure(exception);
        }
    }

    public async Task<bool> ImportAsync()
    {
        try
        {
            IEnumerable<string> picked = await _files.ShowOpenFileDialogAsync(
                title: "Import from",
                fileTypeFilter: [ExportFileType, FilePickerFileTypes.All]);
            string? path = picked.FirstOrDefault();
            if (path is null)
            {
                return false;
            }

            ImportFile file = await _exchange.ReadFileAsync(path);
            if (file.Data.Count == 0)
            {
                _feedback.Warning("The file holds nothing to import.");
                return false;
            }

            ExchangeTree tree = ExchangeTree.Build(file.Data, file.ExistingIds);
            ExchangeDialogViewModel form = new(tree);
            ExchangeDialogView view = new() { DataContext = form };

            return await _dialogs.ShowAsync(form, view, "Import", "Import", () => ImportSelectedAsync(tree));
        }
        catch (ExchangeFileException exception)
        {
            _feedback.Error($"The file could not be imported: {exception.Message}", exception);
            return false;
        }
        catch (StorageException exception)
        {
            // Items written before the failure are stored: importing the file again replaces them and adds the rest.
            _feedback.Error($"The import stopped: {exception.Message} Import the file again to finish it.", exception);
            return true;
        }
    }

    /// <summary>False when the picker was cancelled: the dialog shows again, the selection kept.</summary>
    private async Task<bool> ExportSelectedAsync(ExchangeTree tree)
    {
        string? path = await _files.ShowSaveFileDialogAsync(
            title: "Export to",
            suggestedFileName: $"enigma-work-tracker-{DateTime.Today:yyyy-MM-dd}",
            defaultExtension: ExchangeFormat.FileExtension,
            fileTypeChoices: [ExportFileType]);
        if (path is null)
        {
            return false;
        }

        try
        {
            await _exchange.ExportAsync(path, tree.Selected());
        }
        catch (DomainValidationException exception)
        {
            // The stored data is not valid, and the form cannot correct it: the export ends.
            ShowExportFailure(exception);
            return true;
        }

        _feedback.Success($"Exported {ExchangeText.Describe(tree.CountSelected())} to {Path.GetFileName(path)}.");
        return true;
    }

    private void ShowExportFailure(Exception exception) => _feedback.Error($"The export failed: {exception.Message}", exception);

    /// <summary>
    /// False when the confirmation was declined: the dialog shows again, the selection kept. A refusal (a name
    /// already used, say) is thrown before anything is written, and shows above the tree.
    /// </summary>
    private async Task<bool> ImportSelectedAsync(ExchangeTree tree)
    {
        ExchangeCounts existing = tree.CountSelectedExisting();
        if (existing.Total > 0 && !await _feedback.ConfirmAsync("Update existing items", UpdateMessage(existing), "Update"))
        {
            return false;
        }

        WorkspaceData selected = tree.Selected();
        ImportResult result = await _feedback.RunBusyAsync("Importing…", () => _exchange.ImportAsync(selected));
        _feedback.Success($"Imported {ExchangeText.Describe(tree.CountSelected())}: {result.Created.Total} created, {result.Updated.Total} updated.");
        return true;
    }

    /// <summary>"2 projects and 9 tasks already exist here and will be replaced by the file's version. …".</summary>
    private static string UpdateMessage(ExchangeCounts existing)
    {
        string verb = existing.Total == 1 ? "exists" : "exist";
        return $"{ExchangeText.Describe(existing)} already {verb} here and will be replaced by the file's version. This cannot be undone.";
    }
}
