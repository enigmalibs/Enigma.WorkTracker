using System;
using System.Linq;
using System.Threading.Tasks;
using System.Threading;
using Avalonia.Platform.Storage;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Core.Exchange;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>Default <see cref="IPathPicker"/> over the system's pickers.</summary>
/// <remarks>The system closes its own windows: a cancellation only keeps a picker from opening.</remarks>
public sealed class PathPicker : IPathPicker
{
    private static readonly FilePickerFileType ExportFileType = new("Enigma Work Tracker export") { Patterns = ["*." + ExchangeFormat.FileExtension] };

    private readonly IFileDialogService _files;
    private readonly IFolderDialogService _folders;
    private readonly TimeProvider _time;

    public PathPicker(IFileDialogService files, IFolderDialogService folders, TimeProvider time)
    {
        _files = files;
        _folders = folders;
        _time = time;
    }

    public async Task<string?> PickDataFolderAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return (await _folders.ShowOpenFolderDialogAsync(title: "Choose the data folder")).FirstOrDefault();
    }

    // No overwrite prompt: an existing database is opened, not replaced.
    public async Task<string?> PickSqliteFileAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return await _files.ShowSaveFileDialogAsync(
            title: "Choose the SQLite database",
            suggestedFileName: "worktracker",
            defaultExtension: "db",
            showOverwritePrompt: false,
            fileTypeChoices: [new FilePickerFileType("SQLite database") { Patterns = ["*.db"] }]);
    }

    public async Task<string?> PickClaudeExecutableAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return (await _files.ShowOpenFileDialogAsync(
            title: "Choose the Claude Code executable",
            fileTypeFilter: OperatingSystem.IsWindows() ? [new FilePickerFileType("Programs") { Patterns = ["*.exe"] }] : null)).FirstOrDefault();
    }

    public async Task<string?> PickExportTargetAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return await _files.ShowSaveFileDialogAsync(
            title: "Export to",
            suggestedFileName: $"enigma-work-tracker-{_time.GetLocalNow():yyyy-MM-dd}",
            defaultExtension: ExchangeFormat.FileExtension,
            fileTypeChoices: [ExportFileType]);
    }

    public async Task<string?> PickImportFileAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return (await _files.ShowOpenFileDialogAsync(
            title: "Import from",
            fileTypeFilter: [ExportFileType, FilePickerFileTypes.All])).FirstOrDefault();
    }
}
