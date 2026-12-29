using System;
using System.Threading.Tasks;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>For work started where nothing can await it: a property setter, a timer, an event handler.</summary>
public static class TaskExtensions
{
    extension(Task task)
    {
        /// <summary>
        /// Lets the task run on its own; a failure is logged and shown as <paramref name="headline"/> followed by
        /// its message. A cancelled task is not a failure.
        /// </summary>
        public void Observe(IUserFeedback feedback, string headline)
        {
            ArgumentNullException.ThrowIfNull(feedback);
            task.Observe(exception => feedback.Error($"{headline}: {exception.Message}", exception));
        }

        /// <summary>Lets the task run on its own; a failure goes to <paramref name="onFailure"/>, on the calling context.</summary>
        public void Observe(Action<Exception> onFailure)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(onFailure);

            // The one discarded task of the application: it cannot fail unless onFailure itself does.
            _ = WatchAsync(task, onFailure);
        }
    }

    private static async Task WatchAsync(Task task, Action<Exception> onFailure)
    {
        try
        {
            await task;
        }
        catch (OperationCanceledException)
        {
            // Asked for: there is nothing to report.
        }
        catch (Exception exception)
        {
            onFailure(exception);
        }
    }
}
