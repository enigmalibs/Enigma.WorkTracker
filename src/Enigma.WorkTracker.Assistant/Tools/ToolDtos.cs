using System.Collections.Generic;

namespace Enigma.WorkTracker.Assistant.Tools;

// What the assistant's tools return, made of strings, numbers, booleans and lists only: ids are "D" GUIDs,
// dates yyyy-MM-dd, timestamps ISO-8601 UTC, enum values by name.

/// <summary>A list of at most 200 items.</summary>
/// <param name="Total">How many items matched, before the cut.</param>
/// <param name="Truncated"><see langword="true"/> when more items matched than <paramref name="Items"/> holds.</param>
public sealed record ListResult<T>(IReadOnlyList<T> Items, int Total, bool Truncated);

/// <summary>A topic inside a project of <c>list_projects</c>, without its description.</summary>
/// <param name="OpenTasks">Tasks that are neither done nor cancelled.</param>
/// <param name="ClosedTasks">Done and cancelled tasks.</param>
public sealed record TopicSummaryDto(string Id, string Name, bool IsArchived, int OpenTasks, int ClosedTasks, int FollowUps);

/// <summary>A project with its topics in their order.</summary>
/// <param name="Description">Cut to 300 characters in <c>list_projects</c>; whole otherwise.</param>
/// <param name="DescriptionTruncated"><see langword="true"/> when <paramref name="Description"/> was cut.</param>
public sealed record ProjectDto(string Id, string Name, string? Description, bool DescriptionTruncated, bool IsArchived, IReadOnlyList<TopicSummaryDto> Topics);

/// <summary>A topic with its whole description, its project and its counts.</summary>
public sealed record TopicDto(string Id, string Name, string? Description, bool IsArchived, string ProjectId, string Project, int OpenTasks, int ClosedTasks, int FollowUps);

/// <summary>A task as the assistant sees it, with where it lives.</summary>
/// <param name="Kind">The kind's name, e.g. <c>PhoneCall</c>.</param>
/// <param name="Description">Cut to 300 characters in lists; whole from <c>get_task</c> and the write tools.</param>
/// <param name="DescriptionTruncated"><see langword="true"/> when <paramref name="Description"/> was cut.</param>
public sealed record TaskDto(
    string Id,
    string Title,
    string Kind,
    string Status,
    string Priority,
    string? Requester,
    string? DueDate,
    IReadOnlyList<string> Tags,
    string? Description,
    bool DescriptionTruncated,
    string TopicId,
    string Topic,
    string ProjectId,
    string Project,
    string CreatedAt,
    string? CompletedAt);

/// <summary>A follow-up as the assistant sees it, with where it lives.</summary>
/// <param name="Kind">The kind's name, e.g. <c>PhoneCall</c>.</param>
/// <param name="OccurredAt"><c>yyyy-MM-ddTHH:mm</c> (local) when <paramref name="Precision"/> is <c>Exact</c>; <c>yyyy-MM-dd</c> otherwise.</param>
/// <param name="Precision"><c>Exact</c>, <c>Day</c> or <c>Approximate</c>.</param>
/// <param name="Description">Cut to 300 characters unless whole was asked (<c>get_follow_up</c>, <c>includeDescriptions</c>).</param>
/// <param name="DescriptionTruncated"><see langword="true"/> when <paramref name="Description"/> was cut.</param>
public sealed record FollowUpDto(
    string Id,
    string Title,
    string Kind,
    string OccurredAt,
    string Precision,
    string? Description,
    bool DescriptionTruncated,
    string TopicId,
    string Topic,
    string ProjectId,
    string Project);

/// <summary>Something that needs attention, about a task.</summary>
public sealed record ReminderDto(
    string Kind,
    string Severity,
    string Title,
    string Detail,
    string? Date,
    string TaskId,
    string TopicId,
    string Topic,
    string ProjectId,
    string Project);

/// <summary>A tag and the number of tasks that carry it.</summary>
public sealed record TagDto(string Tag, int Count);

/// <summary>One deleted task or follow-up, with its title so the model can tell the user what went.</summary>
public sealed record DeletedItemDto(string Id, string Title);

/// <summary>The result of a delete tool.</summary>
/// <param name="NotFound">The ids that matched nothing (already deleted, or never existed).</param>
public sealed record DeleteResult(IReadOnlyList<DeletedItemDto> Deleted, IReadOnlyList<string> NotFound);

/// <summary>A file the assistant saved, with its full path to give the user.</summary>
public sealed record SavedFileDto(string Path, long Bytes);

/// <summary>What deleting a project or a topic removed with it, so the model can tell the user.</summary>
/// <param name="Name">The name of the deleted project or topic.</param>
/// <param name="Topics">Topics deleted: 1 for a topic.</param>
public sealed record CascadeDeleteResult(string Id, string Name, int Topics, int Tasks, int FollowUps);
