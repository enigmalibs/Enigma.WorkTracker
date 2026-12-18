using System;
using System.Collections.Generic;

namespace Enigma.WorkTracker.Core.Domain;

/// <summary>A unit of work inside a topic.</summary>
public sealed record TaskItem
{
    public required Guid Id { get; init; }

    public required Guid TopicId { get; init; }

    public required string Title { get; init; }

    /// <summary>Markdown.</summary>
    public string? Description { get; init; }

    public TaskItemStatus Status { get; init; } = TaskItemStatus.Todo;

    public TaskPriority Priority { get; init; } = TaskPriority.Normal;

    /// <summary>What it is about; shown as an icon.</summary>
    public ActivityKind Kind { get; init; } = ActivityKind.General;

    /// <summary>The client or person who asked for the task.</summary>
    public string? Requester { get; init; }

    public DateOnly? DueDate { get; init; }

    /// <summary>Lower-case free-text tags, in the order given, without duplicates.</summary>
    public IReadOnlyList<string> Tags { get; init; } = [];

    public required DateTimeOffset CreatedAt { get; init; }

    public required DateTimeOffset UpdatedAt { get; init; }

    /// <summary>When the task last became <see cref="TaskItemStatus.Done"/>; null otherwise.</summary>
    public DateTimeOffset? CompletedAt { get; init; }
}
