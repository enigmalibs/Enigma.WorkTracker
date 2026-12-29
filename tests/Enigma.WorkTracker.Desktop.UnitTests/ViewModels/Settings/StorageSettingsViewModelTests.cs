using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.ViewModels.Settings;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.ViewModels.Settings;

public sealed class StorageSettingsViewModelTests : IDisposable
{
    private readonly AppPaths _paths = new(Path.Combine(Path.GetTempPath(), "worktracker-storage-tests-" + Guid.NewGuid().ToString("N")));
    private readonly FakeAppSettingsStore _settings = new();
    private readonly RecordingFeedback _feedback = new();

    public StorageSettingsViewModelTests() => _paths.EnsureCreated();

    public void Dispose() => Directory.Delete(_paths.RootDirectory, recursive: true);

    private StorageSettingsViewModel Open()
    {
        WorkTrackerStoreFactory factory = new(_paths, new PlainSecretProtector(), NullLoggerFactory.Instance);
        StorageSwitchService service = new(_settings, factory, new InMemoryWorkTrackerStore(), new StorageTransferService());
        FakeStorageDialogs dialogs = new();
        return new StorageSettingsViewModel(service, dialogs, dialogs, _feedback);
    }

    private static void Choose(StorageSettingsViewModel section, StorageProviderKind kind)
        => section.SelectedProvider = section.Providers.Single(option => option.Kind == kind);

    [Fact]
    public async Task TheSavedConnectionString_IsNeverShown()
    {
        StorageSettings saved = new() { Provider = StorageProviderKind.PostgreSql, ConnectionString = "plain:Password=secret" };
        await _settings.SaveAsync(new AppSettings { Storage = saved }, TestContext.Current.CancellationToken);

        StorageSettingsViewModel section = Open();

        Assert.Equal(StorageProviderKind.PostgreSql, section.SelectedProvider.Kind);
        Assert.Equal(string.Empty, section.ConnectionString);
        Assert.Equal("Leave empty to keep the saved connection string.", section.ConnectionStringCaption);
        Assert.DoesNotContain("secret", section.CurrentDescription, StringComparison.Ordinal);
    }

    [Fact]
    public void TheProvider_DecidesWhatIsAsked()
    {
        StorageSettingsViewModel section = Open();
        Assert.Equal((true, false, false), (section.IsJson, section.IsDatabase, section.IsSqlite));

        Choose(section, StorageProviderKind.Sqlite);
        Assert.Equal((false, true, true), (section.IsJson, section.IsDatabase, section.IsSqlite));

        Choose(section, StorageProviderKind.MySql);
        Assert.Equal((false, true, false), (section.IsJson, section.IsDatabase, section.IsSqlite));
    }

    [Fact]
    public async Task AServer_NeedsAConnectionString()
    {
        StorageSettingsViewModel section = Open();
        Choose(section, StorageProviderKind.PostgreSql);

        await section.TestCommand.ExecuteAsync(null);
        await section.ApplyCommand.ExecuteAsync(null);

        Assert.Equal([("Warning", "Enter a connection string."), ("Warning", "Enter a connection string.")], _feedback.Shown);
        Assert.Equal(0, _settings.Saves);
    }

    [Fact]
    public async Task ATest_SaysTheStorageIsReachable_AndSavesNothing()
    {
        StorageSettingsViewModel section = Open();
        section.JsonDirectory = Path.Combine(_paths.RootDirectory, "tested");

        await section.TestCommand.ExecuteAsync(null);

        Assert.Equal([("Success", "The storage is reachable.")], _feedback.Shown);
        Assert.Equal(0, _settings.Saves);
        Assert.False(section.IsBusy);
    }

    [Fact]
    public async Task Apply_SavesTheChoice_ThenOffersARestart()
    {
        StorageSettingsViewModel section = Open();
        section.JsonDirectory = Path.Combine(_paths.RootDirectory, "other");

        await section.ApplyCommand.ExecuteAsync(null);

        Assert.Equal(section.JsonDirectory, _settings.Current.Storage.JsonDirectory);
        Assert.Equal(["Storage changed"], _feedback.Confirmations);
    }

    [Fact]
    public async Task AStorageThatCannotBeOpened_IsShown_AndNotSaved()
    {
        string file = Path.Combine(_paths.RootDirectory, "a-file");
        await File.WriteAllTextAsync(file, string.Empty, TestContext.Current.CancellationToken);
        StorageSettingsViewModel section = Open();
        section.JsonDirectory = file;

        await section.TestCommand.ExecuteAsync(null);
        await section.ApplyCommand.ExecuteAsync(null);

        Assert.Equal(["Error", "Error"], _feedback.Shown.Select(shown => shown.Kind));
        Assert.Equal(0, _settings.Saves);
        Assert.Empty(_feedback.Confirmations);
        Assert.True(section.ApplyCommand.CanExecute(null));
    }
}
