using System;
using System.Collections.Generic;

namespace Enigma.WorkTracker.Core.Domain;

/// <summary>The editable fields of a <see cref="TaskItem"/>; another <see cref="TopicId"/> moves the task.</summary>
public sealed record TaskDraft
{
    public required Guid TopicId { get; init; }

    public required string Title { get; init; }

    public string? Description { get; init; }

    public TaskItemStatus Status { get; init; } = TaskItemStatus.Todo;

    public TaskPriority Priority { get; init; } = TaskPriority.Normal;

    /// <summary>What it is about; shown as an icon.</summary>
    public ActivityKind Kind { get; init; } = ActivityKind.General;

    public string? Requester { get; init; }

    public DateOnly? DueDate { get; init; }

    /// <summary>The tags as typed; the service normalizes them.</summary>
    public IReadOnlyList<string> Tags { get; init; } = [];
}
