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
