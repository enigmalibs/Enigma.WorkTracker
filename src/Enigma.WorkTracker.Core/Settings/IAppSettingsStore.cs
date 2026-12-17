using System;
using System.Threading;
using System.Threading.Tasks;

namespace Enigma.WorkTracker.Core.Settings;

/// <summary>Loads and saves the user settings.</summary>
public interface IAppSettingsStore
{
    /// <summary>The settings in effect: the defaults until <see cref="Load"/> runs.</summary>
    AppSettings Current { get; }

    /// <summary>Raised after a successful <see cref="SaveAsync"/>.</summary>
    event EventHandler? Changed;

    /// <summary>
    /// Reads the settings file. Synchronous on purpose: one small local file, read once at process start.
    /// </summary>
    void Load();

    /// <summary>Persists <paramref name="settings"/> and makes them <see cref="Current"/>.</summary>
    Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default);
}
