using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Core.Storage.Json;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Enigma.WorkTracker.Core.UnitTests.Storage;

public sealed class StorageSwitchServiceTests : IAsyncDisposable
{
    private readonly AppPaths _paths = new(Path.Combine(Path.GetTempPath(), "worktracker-switch-" + Guid.NewGuid().ToString("N")));
    private readonly JsonAppSettingsStore _settings;
    private readonly WorkTrackerStoreFactory _factory;
    private readonly JsonWorkTrackerStore _live;
    private readonly StorageSwitchService _service;

    public StorageSwitchServiceTests()
    {
        _paths.EnsureCreated();
        _settings = new JsonAppSettingsStore(_paths, TimeProvider.System, NullLogger<JsonAppSettingsStore>.Instance);
        _settings.Load();
        _factory = new WorkTrackerStoreFactory(_paths, new PlainSecretProtector(), NullLoggerFactory.Instance);
        _live = new JsonWorkTrackerStore(_paths.DefaultDataDirectory, NullLogger<JsonWorkTrackerStore>.Instance);
        _service = new StorageSwitchService(_settings, _factory, _live, new StorageTransferService());
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask DisposeAsync()
    {
        await _live.DisposeAsync();
        if (Directory.Exists(_paths.RootDirectory))
        {
            Directory.Delete(_paths.RootDirectory, recursive: true);
        }
    }

    [Fact]
    public void DescribeCurrent_NamesTheProviderAndLocation()
    {
        Assert.Equal($"JSON files in {_paths.DefaultDataDirectory}", _service.DescribeCurrent());
        Assert.False(_service.SecretsAreEncrypted);
    }

    [Fact]
    public async Task Apply_WhenTheSettingsCannotBeSaved_LeavesTheNewStorageAlone()
    {
        FakeAppSettingsStore settings = new() { LoadFailure = new StorageException("unreadable") };
        StorageSwitchService service = new(settings, _factory, _live, new StorageTransferService());
        string folder = Path.Combine(_paths.RootDirectory, "elsewhere");

        await Assert.ThrowsAsync<StorageException>(() => service.ApplyAsync(new StorageSettings { JsonDirectory = folder }, copyData: true, Ct));

        Assert.False(Directory.Exists(folder));
        Assert.Equal(0, settings.Saves);
    }

    [Fact]
    public async Task Apply_SavesProtectedSettings_AndCopiesTheData()
    {
        await _live.InitializeAsync(Ct);
        Project project = Entities.Project("ERP");
        await _live.Projects.InsertAsync(project, Ct);
        string sqlite = Path.Combine(_paths.RootDirectory, "db", "copy.db");

        await _service.ApplyAsync(
            new StorageSettings { Provider = StorageProviderKind.Sqlite, ConnectionString = $" Data Source={sqlite};Pooling=False ", JsonDirectory = "ignored" },
            copyData: true,
            Ct);

        JsonAppSettingsStore reloaded = new(_paths, TimeProvider.System, NullLogger<JsonAppSettingsStore>.Instance);
        reloaded.Load();
        Assert.Equal(StorageProviderKind.Sqlite, reloaded.Current.Storage.Provider);
        Assert.Equal($"plain:Data Source={sqlite};Pooling=False", reloaded.Current.Storage.ConnectionString);
        Assert.Null(reloaded.Current.Storage.JsonDirectory);
        await using IWorkTrackerStore copy = _factory.Create(reloaded.Current.Storage);
        await copy.InitializeAsync(Ct);
        Assert.Equal([project], await copy.Projects.GetAllAsync(Ct));
        Assert.Equal($"JSON files in {_paths.DefaultDataDirectory}", _service.DescribeCurrent());
    }

    [Fact]
    public async Task Apply_Json_DropsTheConnectionString()
    {
        string directory = Path.Combine(_paths.RootDirectory, "other-json");

        await _service.ApplyAsync(new StorageSettings { JsonDirectory = $" {directory} ", ConnectionString = "Host=db" }, copyData: false, Ct);

        Assert.Equal(directory, _settings.Current.Storage.JsonDirectory);
        Assert.Null(_settings.Current.Storage.ConnectionString);
    }

    [Fact]
    public async Task FailingCandidate_LeavesTheSettingsUnchanged()
    {
        string broken = Path.Combine(_paths.RootDirectory, "broken");
        Directory.CreateDirectory(broken);
        await File.WriteAllTextAsync(Path.Combine(broken, "tasks.json"), "not json", Ct);
        AppSettings before = _settings.Current;

        await Assert.ThrowsAsync<StorageException>(() => _service.ApplyAsync(new StorageSettings { JsonDirectory = broken }, copyData: false, Ct));
        await Assert.ThrowsAsync<StorageException>(() => _service.ApplyAsync(new StorageSettings { Provider = StorageProviderKind.PostgreSql }, copyData: false, Ct));
        await Assert.ThrowsAsync<StorageException>(() => _service.ApplyAsync(new StorageSettings { Provider = StorageProviderKind.SqlServer, ConnectionString = " " }, copyData: false, Ct));

        Assert.Equal(before, _settings.Current);
        Assert.False(File.Exists(_paths.SettingsFilePath));
    }

    [Fact]
    public async Task Test_InitialisesTheCandidate()
    {
        string directory = Path.Combine(_paths.RootDirectory, "tested");

        await _service.TestAsync(new StorageSettings { JsonDirectory = directory }, Ct);

        Assert.True(Directory.Exists(directory));
        Assert.False(File.Exists(_paths.SettingsFilePath));
    }
}
