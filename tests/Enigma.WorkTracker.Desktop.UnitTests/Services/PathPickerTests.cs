using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.Services;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Services;

public sealed class PathPickerTests
{
    [Fact]
    public async Task AnExport_IsOfferedTodaysDate_AsTheUserReadsIt()
    {
        // Past midnight where the user is, the day before in UTC.
        FixedTimeProvider time = new(new DateTimeOffset(2026, 12, 29, 22, 30, 0, TimeSpan.Zero), TimeZoneInfo.CreateCustomTimeZone("Test", TimeSpan.FromHours(3), null, null));
        SaveDialog dialog = new();
        PathPicker picker = new(dialog, new FolderDialogService(), time);

        await picker.PickExportTargetAsync(TestContext.Current.CancellationToken);

        Assert.Equal("enigma-work-tracker-2026-12-30", dialog.Options?.SuggestedFileName);
    }

    /// <summary>A save dialog the user closes without choosing.</summary>
    private sealed class SaveDialog : IFileDialogService
    {
        public FilePickerSaveOptions? Options { get; private set; }

        // The library asks only whether there is one.
        public IStorageProvider? StorageProvider { get; } = DispatchProxy.Create<IStorageProvider, UnusedProvider>();

        public void SetStorageProvider(IStorageProvider storageProvider) => throw new NotSupportedException();

        public Task<IReadOnlyList<IStorageFile>> ShowOpenFileDialogAsync(FilePickerOpenOptions options) => throw new NotSupportedException();

        public Task<IStorageFile?> ShowSaveFileDialogAsync(FilePickerSaveOptions options)
        {
            Options = options;
            return Task.FromResult<IStorageFile?>(null);
        }
    }
    /// <summary>A storage provider nothing is asked of.</summary>
    public class UnusedProvider : DispatchProxy
    {
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) => throw new NotSupportedException(targetMethod?.Name);
    }
}
