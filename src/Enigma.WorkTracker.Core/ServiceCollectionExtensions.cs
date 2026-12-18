using System;
using Enigma.WorkTracker.Core.Exchange;
using Enigma.WorkTracker.Core.Reminders;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Core.Storage;
using Microsoft.Extensions.DependencyInjection;

namespace Enigma.WorkTracker.Core;

/// <summary>Registers the Core services.</summary>
public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the application paths, the settings store, the clock, the storage chosen in the
        /// settings and the application services. The settings must be loaded before the store is resolved.
        /// </summary>
        public IServiceCollection AddWorkTrackerCore(IAppPaths paths)
        {
            ArgumentNullException.ThrowIfNull(paths);

            services.AddSingleton(paths);
            services.AddSingleton<IAppSettingsStore, JsonAppSettingsStore>();
            services.AddSingleton(TimeProvider.System);

            if (OperatingSystem.IsWindows())
            {
                services.AddSingleton<ISecretProtector, DpapiSecretProtector>();
            }
            else
            {
                services.AddSingleton<ISecretProtector, PlainSecretProtector>();
            }

            services.AddSingleton<IWorkTrackerStoreFactory, WorkTrackerStoreFactory>();
            services.AddSingleton<StorageTransferService>();
            services.AddSingleton<StorageSwitchService>();
            services.AddSingleton(CreateStore);

            services.AddSingleton<DataWriteLock>();
            services.AddSingleton<IDataChangeNotifier, DataChangeNotifier>();
            services.AddSingleton<IProjectService, ProjectService>();
            services.AddSingleton<ITopicService, TopicService>();
            services.AddSingleton<IWorkspaceService, WorkspaceService>();
            services.AddSingleton<ITaskService, TaskService>();
            services.AddSingleton<IFollowUpService, FollowUpService>();
            services.AddSingleton<IReminderService, ReminderService>();
            services.AddSingleton<IWorkspaceExchangeService, WorkspaceExchangeService>();
            return services;
        }
    }

    // A store the settings cannot even describe is replaced by one that reports the error on use, so
    // the settings page (which needs the store) stays reachable to fix the settings.
    private static IWorkTrackerStore CreateStore(IServiceProvider provider)
    {
        try
        {
            return provider.GetRequiredService<IWorkTrackerStoreFactory>().Create(provider.GetRequiredService<IAppSettingsStore>().Current.Storage);
        }
        catch (StorageException exception)
        {
            return new UnavailableWorkTrackerStore(exception);
        }
    }
}
