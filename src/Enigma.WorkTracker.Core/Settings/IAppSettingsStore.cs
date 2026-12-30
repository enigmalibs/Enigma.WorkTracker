using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Storage;

namespace Enigma.WorkTracker.Core.Settings;

/// <summary>Loads and saves the user settings.</summary>
public interface IAppSettingsStore
{
    /// <summary>The settings in effect: the defaults until <see cref="Load"/> runs.</summary>
    AppSettings Current { get; }

    /// <summary>Raised after a successful <see cref="SaveAsync"/>.</summary>
    event EventHandler? Changed;

    /// <summary>
    /// Why the last <see cref="Load"/> could not use the settings file; <see langword="null"/> when it could, or when
    /// there is none. The file still holds the user's settings while <see cref="Current"/> holds the defaults.
    /// </summary>
    StorageException? LoadFailure { get; }

    /// <summary>
    /// Reads the settings file. Synchronous on purpose: one small local file, read once at process start. A file
    /// that cannot be read never throws: see <see cref="LoadFailure"/>.
    /// </summary>
    void Load();

    /// <summary>Checks that the settings can be saved, before work that only makes sense if they are.</summary>
    /// <exception cref="StorageException">There is a <see cref="LoadFailure"/>: saving would replace the user's settings with the defaults.</exception>
    void EnsureWritable();

    /// <summary>Persists <paramref name="settings"/> and makes them <see cref="Current"/>.</summary>
    /// <inheritdoc cref="EnsureWritable" path="/exception"/>
    Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default);
}
