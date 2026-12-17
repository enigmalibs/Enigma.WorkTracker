using System;
using Enigma.WorkTracker.Core.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace Enigma.WorkTracker.Core;

/// <summary>Registers the Core services.</summary>
public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the application paths, the settings store and the clock. The settings must be
        /// loaded before the services that read them are resolved.
        /// </summary>
        public IServiceCollection AddWorkTrackerCore(IAppPaths paths)
        {
            ArgumentNullException.ThrowIfNull(paths);

            services.AddSingleton(paths);
            services.AddSingleton<IAppSettingsStore, JsonAppSettingsStore>();
            services.AddSingleton(TimeProvider.System);
            return services;
        }
    }
}
