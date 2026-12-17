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

/// <summary>What deleting a project or a topic removed with it, so the model can tell the user.</summary>
/// <param name="Name">The name of the deleted project or topic.</param>
/// <param name="Topics">Topics deleted: 1 for a topic.</param>
public sealed record CascadeDeleteResult(string Id, string Name, int Topics, int Tasks, int FollowUps);
