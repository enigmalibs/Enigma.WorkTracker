using System;
using System.IO;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Exchange;
using Enigma.WorkTracker.Core.Reminders;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Core.Storage.Json;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Enigma.WorkTracker.Core.UnitTests;

public sealed class ServiceCollectionExtensionsTests : IDisposable
{
    private static readonly ServiceProviderOptions Strict = new() { ValidateOnBuild = true, ValidateScopes = true };

    private readonly AppPaths _paths = new(Path.Combine(Path.GetTempPath(), "worktracker-di-" + Guid.NewGuid().ToString("N")));

    public void Dispose()
    {
        if (Directory.Exists(_paths.RootDirectory))
        {
            Directory.Delete(_paths.RootDirectory, recursive: true);
        }
    }

    [Fact]
    public async Task AddWorkTrackerCore_BuildsWithValidation_AndResolvesEveryService()
    {
        await using ServiceProvider provider = new ServiceCollection().AddLogging().AddWorkTrackerCore(_paths).BuildServiceProvider(Strict);

        Assert.Same(_paths, provider.GetRequiredService<IAppPaths>());
        Assert.IsType<JsonAppSettingsStore>(provider.GetRequiredService<IAppSettingsStore>());
        Assert.Same(TimeProvider.System, provider.GetRequiredService<TimeProvider>());
        Assert.NotNull(provider.GetRequiredService<ISecretProtector>());
        Assert.IsType<WorkTrackerStoreFactory>(provider.GetRequiredService<IWorkTrackerStoreFactory>());
        Assert.NotNull(provider.GetRequiredService<StorageTransferService>());
        Assert.NotNull(provider.GetRequiredService<StorageSwitchService>());
        Assert.IsType<JsonWorkTrackerStore>(provider.GetRequiredService<IWorkTrackerStore>());
        Assert.NotNull(provider.GetRequiredService<DataWriteLock>());
        Assert.NotNull(provider.GetRequiredService<IDataChangeNotifier>());
        Assert.NotNull(provider.GetRequiredService<IProjectService>());
        Assert.NotNull(provider.GetRequiredService<ITopicService>());
        Assert.NotNull(provider.GetRequiredService<IWorkspaceService>());
        Assert.NotNull(provider.GetRequiredService<ITaskService>());
        Assert.NotNull(provider.GetRequiredService<IFollowUpService>());
        Assert.NotNull(provider.GetRequiredService<IReminderService>());
        Assert.IsType<WorkspaceExchangeService>(provider.GetRequiredService<IWorkspaceExchangeService>());
    }

    [Fact]
    public async Task EveryService_IsASingleton()
    {
        await using ServiceProvider provider = new ServiceCollection().AddLogging().AddWorkTrackerCore(_paths).BuildServiceProvider(Strict);

        Assert.Same(provider.GetRequiredService<IWorkTrackerStore>(), provider.GetRequiredService<IWorkTrackerStore>());
        Assert.Same(provider.GetRequiredService<DataWriteLock>(), provider.GetRequiredService<DataWriteLock>());
        Assert.Same(provider.GetRequiredService<ITaskService>(), provider.GetRequiredService<ITaskService>());
        Assert.Same(provider.GetRequiredService<IReminderService>(), provider.GetRequiredService<IReminderService>());
    }

    [Fact]
    public async Task UnusableStorageSettings_ResolveAnUnavailableStore()
    {
        await using ServiceProvider provider = new ServiceCollection().AddLogging().AddWorkTrackerCore(_paths).BuildServiceProvider(Strict);
        await provider.GetRequiredService<IAppSettingsStore>().SaveAsync(
            new AppSettings { Storage = new StorageSettings { Provider = StorageProviderKind.SqlServer } },
            TestContext.Current.CancellationToken);

        IWorkTrackerStore store = provider.GetRequiredService<IWorkTrackerStore>();

        Assert.IsType<UnavailableWorkTrackerStore>(store);
        StorageException error = await Assert.ThrowsAsync<StorageException>(() => store.InitializeAsync(TestContext.Current.CancellationToken));
        Assert.Equal("No connection string is configured for SQL Server.", error.Message);
    }
}
