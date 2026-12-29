using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Core.Storage;

namespace Enigma.WorkTracker.Core.Reminders;

/// <summary>Computes the current reminders from the stored tasks, topics and projects.</summary>
public interface IReminderService
{
    /// <summary>
    /// The reminders for today (local date), ordered by severity, then date, then title, narrowed by
    /// <paramref name="filter"/> when one is given.
    /// </summary>
    Task<IReadOnlyList<Reminder>> GetRemindersAsync(ReminderFilter? filter = null, CancellationToken cancellationToken = default);
}

/// <summary>Default <see cref="IReminderService"/>.</summary>
public sealed class ReminderService : IReminderService
{
    private readonly IWorkTrackerStore _store;
    private readonly IAppSettingsStore _settings;
    private readonly TimeProvider _time;

    public ReminderService(IWorkTrackerStore store, IAppSettingsStore settings, TimeProvider time)
    {
        _store = store;
        _settings = settings;
        _time = time;
    }

    public async Task<IReadOnlyList<Reminder>> GetRemindersAsync(ReminderFilter? filter = null, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<TaskItem> tasks = await _store.Tasks.GetWithoutDescriptionAsync(includeClosed: false, cancellationToken).ConfigureAwait(false);
        IReadOnlyList<Topic> topics = await _store.Topics.GetAllAsync(cancellationToken).ConfigureAwait(false);
        IReadOnlyList<Project> projects = await _store.Projects.GetAllAsync(cancellationToken).ConfigureAwait(false);
        DateOnly today = DateOnly.FromDateTime(_time.GetLocalNow().DateTime);
        IReadOnlyList<Reminder> reminders = ReminderCalculator.Calculate(tasks, topics, projects, today, _settings.Current.Reminders, _time.LocalTimeZone);
        return filter is null ? reminders : filter.Apply(reminders);
    }
}
