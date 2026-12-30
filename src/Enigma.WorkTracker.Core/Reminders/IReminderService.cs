using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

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
