using System;
using System.IO;
using System.Threading.Tasks;
using System.Threading;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Exchange;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Desktop.Presentation;
using Enigma.WorkTracker.Desktop.ViewModels.Exchange;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>
/// Default <see cref="IWorkspaceExchanger"/>: an export shows the tree in the window's dialog, then the file
/// picker; an import shows the picker, then the tree of the file's content.
/// </summary>
public sealed class WorkspaceExchanger : IWorkspaceExchanger
{
    private readonly IWorkspaceExchangeService _exchange;
    private readonly IFormDialogService _dialogs;
    private readonly IPathPicker _picker;
    private readonly IUserFeedback _feedback;

    public WorkspaceExchanger(IWorkspaceExchangeService exchange, IFormDialogService dialogs, IPathPicker picker, IUserFeedback feedback)
    {
        _exchange = exchange;
        _dialogs = dialogs;
        _picker = picker;
        _feedback = feedback;
    }

    public async Task ExportAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            WorkspaceData workspace = await _exchange.ReadWorkspaceAsync(cancellationToken);
            if (workspace.Count == 0)
            {
                _feedback.Info("There is nothing to export.");
                return;
            }

            ExchangeTree tree = ExchangeTree.Build(workspace);
            ExchangeDialogViewModel form = new(tree);
            await _dialogs.ShowAsync(form, "Export", "Export", () => ExportSelectedAsync(tree, cancellationToken), cancellationToken);
        }
        catch (Exception exception) when (exception is ExchangeFileException or StorageException)
        {
            ShowExportFailure(exception);
        }
    }

    public async Task<bool> ImportAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            if (await _picker.PickImportFileAsync(cancellationToken) is not { } path)
            {
                return false;
            }

            ImportFile file = await _exchange.ReadFileAsync(path, cancellationToken);
            if (file.Data.Count == 0)
            {
                _feedback.Warning("The file holds nothing to import.");
                return false;
            }

            ExchangeTree tree = ExchangeTree.Build(file.Data, file.ExistingIds);
            ExchangeDialogViewModel form = new(tree);
            return await _dialogs.ShowAsync(form, "Import", "Import", () => ImportSelectedAsync(tree, cancellationToken), cancellationToken);
        }
        catch (ExchangeFileException exception)
        {
            _feedback.Error("The file could not be imported", exception);
            return false;
        }
        catch (StorageException exception)
        {
            // Items written before the failure are stored: importing the file again replaces them and adds the rest.
            _feedback.Error("The import stopped", exception, "Import the file again to finish it.");
            return true;
        }
    }

    /// <summary>False when the picker was cancelled: the dialog shows again, the selection kept.</summary>
    private async Task<bool> ExportSelectedAsync(ExchangeTree tree, CancellationToken cancellationToken)
    {
        if (await _picker.PickExportTargetAsync(cancellationToken) is not { } path)
        {
            return false;
        }

        try
        {
            await _exchange.ExportAsync(path, tree.Selected(), cancellationToken);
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

    private void ShowExportFailure(Exception exception) => _feedback.Error("The export failed", exception);

    /// <summary>
    /// False when the confirmation was declined: the dialog shows again, the selection kept. A refusal (a name
    /// already used, say) is thrown before anything is written, and shows above the tree.
    /// </summary>
    private async Task<bool> ImportSelectedAsync(ExchangeTree tree, CancellationToken cancellationToken)
    {
        ExchangeCounts existing = tree.CountSelectedExisting();
        if (existing.Total > 0 && !await _feedback.ConfirmAsync("Update existing items", UpdateMessage(existing), "Update", cancellationToken))
        {
            return false;
        }

        WorkspaceData selected = tree.Selected();
        ImportResult result = await _feedback.RunBusyAsync("Importing…", () => _exchange.ImportAsync(selected, cancellationToken), cancellationToken);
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
