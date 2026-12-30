namespace Enigma.WorkTracker.Core.Domain;

/// <summary>Behaviour attached to <see cref="TaskItemStatus"/>.</summary>
public static class TaskItemStatusExtensions
{
    extension(TaskItemStatus status)
    {
        /// <summary><see langword="true"/> for <see cref="TaskItemStatus.Done"/> and <see cref="TaskItemStatus.Cancelled"/>.</summary>
        public bool IsClosed() => status is TaskItemStatus.Done or TaskItemStatus.Cancelled;
    }
}
