using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using Enigma.Avalonia.Desktop.Services;

namespace Enigma.WorkTracker.Desktop.UnitTests.Fakes;

/// <summary>File and folder pickers the user always closes without choosing.</summary>
public sealed class FakeStorageDialogs : IFileDialogService, IFolderDialogService
{
    public IStorageProvider? StorageProvider => null;

    public void SetStorageProvider(IStorageProvider storageProvider)
    {
    }

    public Task<IReadOnlyList<IStorageFile>> ShowOpenFileDialogAsync(FilePickerOpenOptions options) => Task.FromResult<IReadOnlyList<IStorageFile>>([]);

    public Task<IStorageFile?> ShowSaveFileDialogAsync(FilePickerSaveOptions options) => Task.FromResult<IStorageFile?>(null);

    public Task<IReadOnlyList<IStorageFolder>> ShowOpenFolderDialogAsync(FolderPickerOpenOptions options) => Task.FromResult<IReadOnlyList<IStorageFolder>>([]);
}
