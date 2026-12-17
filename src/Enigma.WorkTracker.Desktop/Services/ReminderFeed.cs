using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Reminders;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Core.Settings;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>
/// What makes the reminders stale: a data change, or a settings save (the thresholds). Resolved together so
/// that <see cref="ReminderFeed"/>'s constructor stays within the house limit of four dependencies.
/// </summary>
public sealed record ReminderFeedTriggers(IDataChangeNotifier Notifier, IAppSettingsStore Settings);

/// <summary>The Dashboard's data gateway: the current reminders, completing a task, and staleness notifications.</summary>
public sealed class ReminderFeed
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromMinutes(15);

    private readonly IReminderService _reminders;
    private readonly ITaskService _tasks;
    private readonly TimeProvider _time;
    private DispatcherTimer? _timer;
    private int _invalidationPending;

    public ReminderFeed(IReminderService reminders, ITaskService tasks, ReminderFeedTriggers triggers, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(triggers);
        _reminders = reminders;
        _tasks = tasks;
        _time = time;
        triggers.Notifier.Changed += (_, _) => RaiseInvalidated();
        triggers.Settings.Changed += (_, _) => RaiseInvalidated();
    }

    /// <summary>
    /// Raised on the UI thread after any data change or settings save, and every 15 minutes so that the
    /// reminders follow the change of day; notifications arriving before it runs raise it once.
    /// </summary>
    public event EventHandler? Invalidated;

    /// <summary>Today, in the local time zone.</summary>
    public DateOnly Today => DateOnly.FromDateTime(_time.GetLocalNow().DateTime);

    public Task<IReadOnlyList<Reminder>> LoadAsync(CancellationToken cancellationToken = default)
    {
        // Started from the first load, which runs on the UI thread that owns the timer.
        if (_timer is null)
        {
            _timer = new DispatcherTimer { Interval = RefreshInterval };
            _timer.Tick += (_, _) => RaiseInvalidated();
            _timer.Start();
        }

        // Unfiltered: the page filters what it shows.
        return _reminders.GetRemindersAsync(cancellationToken: cancellationToken);
    }

    public Task CompleteTaskAsync(Guid taskId, CancellationToken cancellationToken = default)
        => _tasks.SetStatusAsync(taskId, TaskItemStatus.Done, cancellationToken);

    private void RaiseInvalidated()
    {
        // Any thread: the assistant changes data from its own threads.
        if (Interlocked.Exchange(ref _invalidationPending, 1) == 1)
        {
            return;
        }

        Dispatcher.UIThread.Post(() =>
        {
            Interlocked.Exchange(ref _invalidationPending, 0);
            Invalidated?.Invoke(this, EventArgs.Empty);
        });
    }
}
