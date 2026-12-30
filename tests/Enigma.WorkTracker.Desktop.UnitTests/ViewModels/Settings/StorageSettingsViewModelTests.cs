using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.Services;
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
    private readonly FakePathPicker _picker = new();
    private readonly CountingRestarter _restarter = new();

    public StorageSettingsViewModelTests() => _paths.EnsureCreated();

    public void Dispose() => Directory.Delete(_paths.RootDirectory, recursive: true);

    private StorageSettingsViewModel Open()
    {
        WorkTrackerStoreFactory factory = new(_paths, new PlainSecretProtector(), NullLoggerFactory.Instance);
        StorageSwitchService service = new(_settings, factory, new InMemoryWorkTrackerStore(), new StorageTransferService());
        return new StorageSettingsViewModel(service, _picker, _restarter, _feedback);
    }

    private static void Choose(StorageSettingsViewModel section, StorageProviderKind kind)
        => section.SelectedProvider = section.Providers.Single(option => option.Kind == kind);

    [Fact]
    public void NoExample_TurnsTheCheckOfTheServersIdentityOff_ButSqlServersNoteSaysWhenToDoIt()
    {
        StorageSettingsViewModel section = Open();

        Assert.All(section.Providers, provider => Assert.DoesNotContain("TrustServerCertificate", provider.Watermark, StringComparison.OrdinalIgnoreCase));
        foreach (StorageProviderOption provider in section.Providers)
        {
            section.SelectedProvider = provider;
            Assert.Equal(provider.Kind == StorageProviderKind.SqlServer, section.ConnectionStringCaption.Contains("Only for a test server on this computer", StringComparison.Ordinal));
        }

    }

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
        Assert.Equal(0, _restarter.Restarts);
    }

    [Fact]
    public async Task Apply_RestartsOnce_WhenTheUserAgrees()
    {
        _feedback.Confirms = true;
        StorageSettingsViewModel section = Open();
        section.JsonDirectory = Path.Combine(_paths.RootDirectory, "other");

        await section.ApplyCommand.ExecuteAsync(null);

        Assert.Equal(1, _restarter.Restarts);
        Assert.Empty(_feedback.Shown);
    }

    [Fact]
    public async Task ARestartThatFails_IsShown_AndTheChoiceStays()
    {
        _feedback.Confirms = true;
        _restarter.Failure = new InvalidOperationException("no executable");
        StorageSettingsViewModel section = Open();
        section.JsonDirectory = Path.Combine(_paths.RootDirectory, "other");

        await section.ApplyCommand.ExecuteAsync(null);

        Assert.EndsWith("could not restart itself. The application's log has the details. Start it again by hand.", Assert.Single(_feedback.Shown).Message, StringComparison.Ordinal);
        Assert.Equal(section.JsonDirectory, _settings.Current.Storage.JsonDirectory);
    }

    [Fact]
    public async Task APickedPath_FillsTheForm_AndACancelledPickerChangesNothing()
    {
        StorageSettingsViewModel section = Open();
        section.JsonDirectory = "before";

        await section.BrowseJsonDirectoryCommand.ExecuteAsync(null);
        Assert.Equal("before", section.JsonDirectory);

        _picker.Choice = "/data/work";
        await section.BrowseJsonDirectoryCommand.ExecuteAsync(null);
        await section.BrowseSqliteFileCommand.ExecuteAsync(null);

        Assert.Equal("/data/work", section.JsonDirectory);
        Assert.Equal("Data Source=/data/work", section.ConnectionString);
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
        Assert.Equal(0, _restarter.Restarts);
        Assert.True(section.ApplyCommand.CanExecute(null));
    }

    private sealed class CountingRestarter : IAppRestarter
    {
        public int Restarts { get; private set; }

        public Exception? Failure { get; set; }

        public void Restart()
        {
            if (Failure is { } failure)
            {
                throw failure;
            }

            Restarts++;
        }
    }
}
