using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Core.Storage;

namespace Enigma.WorkTracker.Core.UnitTests.Fakes;

/// <summary>An in-memory <see cref="IAppSettingsStore"/> whose settings the test sets.</summary>
public sealed class FakeAppSettingsStore : IAppSettingsStore
{
    public FakeAppSettingsStore(AppSettings? settings = null)
    {
        Current = settings ?? new AppSettings();
    }

    public AppSettings Current { get; private set; }

    /// <summary>How many times the settings were saved.</summary>
    public int Saves { get; private set; }

    /// <summary>Thrown by the next saves, in place of saving.</summary>
    public Exception? SaveFailure { get; set; }

    public event EventHandler? Changed;

    public StorageException? LoadFailure { get; set; }

    public void Load()
    {
    }

    public void EnsureWritable()
    {
        if (LoadFailure is { } failure)
        {
            throw failure;
        }
    }

    public Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
    {
        if (SaveFailure is { } failure)
        {
            return Task.FromException(failure);
        }

        Current = settings;
        Saves++;
        Changed?.Invoke(this, EventArgs.Empty);
        return Task.CompletedTask;
    }
}
