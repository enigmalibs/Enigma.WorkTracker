using System;
using Enigma.WorkTracker.Core.Domain;

namespace Enigma.WorkTracker.Core.Services;

/// <summary>
/// The filters of <see cref="ITaskService.GetAllAsync"/>. A null member does not filter. Closed tasks are left out
/// unless <see cref="IncludeClosed"/> is true or <see cref="Status"/> is set; tasks under an archived project or
/// topic are left out unless <see cref="IncludeArchived"/> is true or <see cref="TopicId"/> is set.
/// </summary>
public sealed record TaskQuery
{
    public Guid? ProjectId { get; init; }

    public Guid? TopicId { get; init; }

    public TaskItemStatus? Status { get; init; }

    public TaskPriority? Priority { get; init; }

    /// <summary>One tag, compared after trim and lower-casing.</summary>
    public string? Tag { get; init; }

    /// <summary>Text searched, ignoring case, in the title, description, requester and tags.</summary>
    public string? Search { get; init; }

    public bool IncludeClosed { get; init; }

    public bool IncludeArchived { get; init; }
}

/// <summary>A tag and the number of tasks that carry it.</summary>
public sealed record TagUsage(string Tag, int Count);
