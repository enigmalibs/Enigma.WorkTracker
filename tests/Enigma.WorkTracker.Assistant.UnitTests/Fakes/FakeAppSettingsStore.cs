using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Core.Storage;

namespace Enigma.WorkTracker.Assistant.UnitTests.Fakes;

/// <summary>An in-memory <see cref="IAppSettingsStore"/> whose settings the test sets.</summary>
public sealed class FakeAppSettingsStore : IAppSettingsStore
{
    public FakeAppSettingsStore(AppSettings? settings = null)
    {
        Current = settings ?? new AppSettings();
    }

    public AppSettings Current { get; private set; }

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
        Current = settings;
        Changed?.Invoke(this, EventArgs.Empty);
        return Task.CompletedTask;
    }
}
