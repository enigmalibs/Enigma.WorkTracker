using System;

namespace Enigma.WorkTracker.Core.Services;

/// <summary>
/// The filters of <see cref="IFollowUpService.GetAllAsync"/>. A null member does not filter. Follow-ups under an
/// archived project or topic are left out unless <see cref="IncludeArchived"/> is true or <see cref="TopicId"/> is set.
/// </summary>
public sealed record FollowUpQuery
{
    public Guid? ProjectId { get; init; }

    public Guid? TopicId { get; init; }

    /// <summary>The first day, inclusive, compared with the date part of <c>OccurredAt</c>.</summary>
    public DateOnly? From { get; init; }

    /// <summary>The last day, inclusive, compared with the date part of <c>OccurredAt</c>.</summary>
    public DateOnly? To { get; init; }

    /// <summary>Text searched, ignoring case, in the title and the description.</summary>
    public string? Search { get; init; }

    public bool IncludeArchived { get; init; }
}
