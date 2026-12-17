using System;

namespace Enigma.WorkTracker.Core.Domain;

/// <summary>The editable fields of a <see cref="Topic"/>; another <see cref="ProjectId"/> moves the topic.</summary>
public sealed record TopicDraft
{
    public required Guid ProjectId { get; init; }

    public required string Name { get; init; }

    public string? Description { get; init; }

    public bool IsArchived { get; init; }
}
