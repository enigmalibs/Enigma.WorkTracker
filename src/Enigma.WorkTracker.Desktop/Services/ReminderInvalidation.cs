using System;
using System.Threading;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Core.Settings;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>
/// Tells when the reminders are stale: after a data change, after a settings save (the thresholds), and every
/// 15 minutes, so that they follow the change of day.
/// </summary>
public sealed class ReminderInvalidation : IDisposable
{
    internal static readonly TimeSpan RefreshInterval = TimeSpan.FromMinutes(15);

    private readonly IUiDispatcher _dispatcher;
    private readonly UiTimer _refresh;
    private int _pending;

    public ReminderInvalidation(IDataChangeNotifier notifier, IAppSettingsStore settings, IUiDispatcher dispatcher, UiTimerFactory timers)
    {
        ArgumentNullException.ThrowIfNull(notifier);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(timers);
        _dispatcher = dispatcher;
        notifier.Changed += (_, _) => Raise();
        settings.Changed += (_, _) => Raise();
        _refresh = timers.Create(Raise);
        _refresh.StartRepeating(RefreshInterval);
    }

    /// <summary>Raised on the UI thread; changes that arrive before it runs raise it once.</summary>
    public event EventHandler? Invalidated;

    public void Dispose() => _refresh.Dispose();

    private void Raise()
    {
        // Any thread: the assistant changes data from its own threads.
        if (Interlocked.Exchange(ref _pending, 1) == 1)
        {
            return;
        }

        _dispatcher.Post(() =>
        {
            Interlocked.Exchange(ref _pending, 0);
            Invalidated?.Invoke(this, EventArgs.Empty);
        });
    }
}
