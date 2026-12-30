using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Settings;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>The application's settings for the ViewModels: their changes are raised on the UI thread.</summary>
public sealed class UiSettings
{
    private readonly IAppSettingsStore _store;

    public UiSettings(IAppSettingsStore store, IUiDispatcher dispatcher)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(dispatcher);
        _store = store;

        // The store raises its event on the thread that saved.
        store.Changed += (_, _) => dispatcher.Post(() => Changed?.Invoke(this, EventArgs.Empty));
    }

    /// <summary>Raised on the UI thread after a save.</summary>
    public event EventHandler? Changed;

    /// <summary>The settings in effect.</summary>
    public AppSettings Current => _store.Current;

    /// <summary>Persists <paramref name="settings"/> and makes them <see cref="Current"/>.</summary>
    public Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default) => _store.SaveAsync(settings, cancellationToken);
}
