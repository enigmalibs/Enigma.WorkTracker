using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Reminders;
using Enigma.WorkTracker.Core.Services;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>The Dashboard's data gateway: the current reminders, completing a task, and staleness notifications.</summary>
public sealed class ReminderFeed
{
    private readonly IReminderService _reminders;
    private readonly ITaskService _tasks;
    private readonly ReminderInvalidation _invalidation;
    private readonly TimeProvider _time;

    public ReminderFeed(IReminderService reminders, ITaskService tasks, ReminderInvalidation invalidation, TimeProvider time)
    {
        _reminders = reminders;
        _tasks = tasks;
        _invalidation = invalidation;
        _time = time;
    }

    /// <summary>Raised on the UI thread when the reminders are to be loaded again.</summary>
    public event EventHandler? Invalidated
    {
        add => _invalidation.Invalidated += value;
        remove => _invalidation.Invalidated -= value;
    }

    /// <summary>Today, in the local time zone.</summary>
    public DateOnly Today => DateOnly.FromDateTime(_time.GetLocalNow().DateTime);

    /// <summary>Every reminder, unfiltered: the page filters what it shows.</summary>
    public Task<IReadOnlyList<Reminder>> LoadAsync(CancellationToken cancellationToken = default)
        => _reminders.GetRemindersAsync(cancellationToken: cancellationToken);

    public Task CompleteTaskAsync(Guid taskId, CancellationToken cancellationToken = default)
        => _tasks.SetStatusAsync(taskId, TaskItemStatus.Done, cancellationToken);
}
