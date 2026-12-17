using System;
using Enigma.WorkTracker.Core.Domain;

namespace Enigma.WorkTracker.Core.UnitTests.Fakes;

/// <summary>Builds entities to insert straight into a store, bypassing the services.</summary>
public static class Entities
{
    public static readonly DateTimeOffset Stamp = new(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);

    public static Project Project(string name, int sortOrder = 0, bool isArchived = false) => new()
    {
        Id = Guid.NewGuid(),
        Name = name,
        SortOrder = sortOrder,
        IsArchived = isArchived,
        CreatedAt = Stamp,
        UpdatedAt = Stamp,
    };

    public static Topic Topic(Guid projectId, string name, int sortOrder = 0, bool isArchived = false) => new()
    {
        Id = Guid.NewGuid(),
        ProjectId = projectId,
        Name = name,
        SortOrder = sortOrder,
        IsArchived = isArchived,
        CreatedAt = Stamp,
        UpdatedAt = Stamp,
    };

    public static TaskItem Task(Guid topicId, string title, TaskItemStatus status = TaskItemStatus.Todo) => new()
    {
        Id = Guid.NewGuid(),
        TopicId = topicId,
        Title = title,
        Status = status,
        CreatedAt = Stamp,
        UpdatedAt = Stamp,
    };

    public static FollowUp FollowUp(Guid topicId, string title, DateTime? occurredAt = null) => new()
    {
        Id = Guid.NewGuid(),
        TopicId = topicId,
        Title = title,
        OccurredAt = occurredAt ?? new DateTime(2026, 11, 30, 10, 0, 0),
        CreatedAt = Stamp,
        UpdatedAt = Stamp,
    };
}
