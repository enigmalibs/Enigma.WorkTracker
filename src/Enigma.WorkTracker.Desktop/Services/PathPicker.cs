using System.Linq;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using Enigma.Avalonia.Desktop.Services;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>Default <see cref="IPathPicker"/> over the system's pickers.</summary>
public sealed class PathPicker : IPathPicker
{
    private readonly IFileDialogService _files;
    private readonly IFolderDialogService _folders;

    public PathPicker(IFileDialogService files, IFolderDialogService folders)
    {
        _files = files;
        _folders = folders;
    }

    public async Task<string?> PickDataFolderAsync()
        => (await _folders.ShowOpenFolderDialogAsync(title: "Choose the data folder")).FirstOrDefault();

    // No overwrite prompt: an existing database is opened, not replaced.
    public Task<string?> PickSqliteFileAsync()
        => _files.ShowSaveFileDialogAsync(
            title: "Choose the SQLite database",
            suggestedFileName: "worktracker",
            defaultExtension: "db",
            showOverwritePrompt: false,
            fileTypeChoices: [new FilePickerFileType("SQLite database") { Patterns = ["*.db"] }]);
}
