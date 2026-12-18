using System.Collections.Generic;

namespace Enigma.WorkTracker.Assistant.Tools;

// The arguments of the write tools, as the model sends them: strings, parsed and checked by the tool
// services. In an update, null leaves a value unchanged and "" clears an optional one.

/// <summary><see langword="null"/> = unchanged, at least one change required; <c>""</c> clears Description.</summary>
public sealed record UpdateProjectArgs
{
    public required string ProjectId { get; init; }

    public string? Name { get; init; }

    /// <summary>Markdown.</summary>
    public string? Description { get; init; }

    public bool? Archived { get; init; }

    /// <summary>The 1-based place among all projects, archived ones included; past the end = last.</summary>
    public int? Position { get; init; }
}

/// <summary><see langword="null"/> = unchanged, at least one change required; <c>""</c> clears Description.</summary>
public sealed record UpdateTopicArgs
{
    public required string TopicId { get; init; }

    public string? Name { get; init; }

    /// <summary>Markdown.</summary>
    public string? Description { get; init; }

    public bool? Archived { get; init; }

    /// <summary>Another project's id moves the topic there, placed last before <see cref="Position"/> applies.</summary>
    public string? ProjectId { get; init; }

    /// <summary>The 1-based place among the topics of its project, archived ones included; past the end = last.</summary>
    public int? Position { get; init; }
}

/// <summary>The filters of <c>list_tasks</c>; a null or blank one does not filter.</summary>
public sealed record ListTasksArgs
{
    public string? ProjectId { get; init; }

    public string? TopicId { get; init; }

    /// <summary>A <c>TaskItemStatus</c> name; a closed one includes closed tasks.</summary>
    public string? Status { get; init; }

    /// <summary>A <c>TaskPriority</c> name.</summary>
    public string? Priority { get; init; }

    public string? Tag { get; init; }

    /// <summary>Text searched in the title, description, requester and tags.</summary>
    public string? Search { get; init; }

    public bool IncludeClosed { get; init; }
}

public sealed record CreateTaskArgs
{
    public required string TopicId { get; init; }

    public required string Title { get; init; }

    /// <summary>Markdown.</summary>
    public string? Description { get; init; }

    /// <summary>A <c>TaskItemStatus</c> name; <see langword="null"/> = Todo.</summary>
    public string? Status { get; init; }

    /// <summary>A <c>TaskPriority</c> name; <see langword="null"/> = Normal.</summary>
    public string? Priority { get; init; }

    /// <summary>An <c>ActivityKind</c> name; <see langword="null"/> = General.</summary>
    public string? Kind { get; init; }

    public string? Requester { get; init; }

    /// <summary>yyyy-MM-dd.</summary>
    public string? DueDate { get; init; }

    public IReadOnlyList<string>? Tags { get; init; }
}

/// <summary><see langword="null"/> = unchanged; <c>""</c> clears Description, Requester and DueDate; Tags replaces all tags, <c>[]</c> clears them.</summary>
public sealed record UpdateTaskArgs
{
    public required string TaskId { get; init; }

    public string? Title { get; init; }

    public string? Description { get; init; }

    public string? Status { get; init; }

    public string? Priority { get; init; }

    /// <summary>An <c>ActivityKind</c> name; <see langword="null"/> = unchanged.</summary>
    public string? Kind { get; init; }

    public string? Requester { get; init; }

    public string? DueDate { get; init; }

    public IReadOnlyList<string>? Tags { get; init; }

    /// <summary>Another topic's id moves the task there.</summary>
    public string? TopicId { get; init; }
}

/// <summary>The filters of <c>list_follow_ups</c>; a null or blank one does not filter.</summary>
public sealed record ListFollowUpsArgs
{
    public string? ProjectId { get; init; }

    public string? TopicId { get; init; }

    /// <summary>The first day, inclusive: yyyy-MM-dd.</summary>
    public string? From { get; init; }

    /// <summary>The last day, inclusive: yyyy-MM-dd.</summary>
    public string? To { get; init; }

    /// <summary>Text searched in the title and the description.</summary>
    public string? Search { get; init; }

    /// <summary>Whole descriptions, and at most 50 follow-ups.</summary>
    public bool IncludeDescriptions { get; init; }
}

public sealed record CreateFollowUpArgs
{
    public required string TopicId { get; init; }

    public required string Title { get; init; }

    /// <summary>yyyy-MM-dd, or yyyy-MM-ddTHH:mm in local time.</summary>
    public required string OccurredAt { get; init; }

    /// <summary>The date is an estimate; the time is dropped.</summary>
    public bool Approximate { get; init; }

    /// <summary>An <c>ActivityKind</c> name; <see langword="null"/> = General.</summary>
    public string? Kind { get; init; }

    /// <summary>Markdown.</summary>
    public string? Description { get; init; }
}

/// <summary>
/// <see langword="null"/> = unchanged; <c>""</c> clears Description. With OccurredAt the date and precision are
/// recomputed (Approximate absent = false); Approximate alone keeps the date.
/// </summary>
public sealed record UpdateFollowUpArgs
{
    public required string FollowUpId { get; init; }

    public string? Title { get; init; }

    public string? OccurredAt { get; init; }

    public bool? Approximate { get; init; }

    /// <summary>An <c>ActivityKind</c> name; <see langword="null"/> = unchanged.</summary>
    public string? Kind { get; init; }

    public string? Description { get; init; }

    /// <summary>Another topic's id moves the follow-up there.</summary>
    public string? TopicId { get; init; }
}
