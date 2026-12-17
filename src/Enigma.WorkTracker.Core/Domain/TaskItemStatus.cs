namespace Enigma.WorkTracker.Core.Domain;

/// <summary>The workflow state of a task. Fixed on purpose: statuses drive behaviour (closed, reminders).</summary>
public enum TaskItemStatus
{
    Idea,
    Todo,
    InProgress,
    Waiting,
    Blocked,
    ToTest,
    Done,
    Cancelled,
}

/// <summary>Behaviour attached to <see cref="TaskItemStatus"/>.</summary>
public static class TaskItemStatusExtensions
{
    extension(TaskItemStatus status)
    {
        /// <summary><see langword="true"/> for <see cref="TaskItemStatus.Done"/> and <see cref="TaskItemStatus.Cancelled"/>.</summary>
        public bool IsClosed() => status is TaskItemStatus.Done or TaskItemStatus.Cancelled;
    }
}
