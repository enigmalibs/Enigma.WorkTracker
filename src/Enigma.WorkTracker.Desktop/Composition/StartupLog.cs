using System;
using Enigma.WorkTracker.Core;
using Enigma.WorkTracker.Core.Diagnostics;
using Enigma.WorkTracker.Core.Settings;
using Microsoft.Extensions.Logging;

namespace Enigma.WorkTracker.Desktop.Composition;

/// <summary>The line a log starts with: what ran, and with which settings.</summary>
public static class StartupLog
{
    extension(ILogger logger)
    {
        /// <summary>
        /// Writes the version, the folder and the settings needed to read the rest of the log. Never where a database
        /// is, nor a secret: people send their log.
        /// </summary>
        public void LogStarting(AppSettings settings, IAppPaths paths)
        {
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentNullException.ThrowIfNull(paths);

            logger.LogInformation(
                "Enigma.WorkTracker {Version} (build {Build}) starting in {RootFolder}: storage {StorageProvider}, assistant file access {FileAccess}, assistant sign-in {Authentication}.",
                ProductInformation.Version,
                ProductInformation.BuildSha ?? "unknown",
                paths.RootDirectory,
                settings.Storage.Provider,
                settings.Assistant.FileAccess,
                settings.Assistant.Authentication);
        }
    }
}
