using System;

namespace Enigma.WorkTracker.Core.Domain;

/// <summary>A subject inside a project; it holds tasks and follow-ups.</summary>
public sealed record Topic
{
    public required Guid Id { get; init; }

    public required Guid ProjectId { get; init; }

    public required string Name { get; init; }

    /// <summary>Markdown.</summary>
    public string? Description { get; init; }

    /// <summary>The position among the topics of its project, from 0.</summary>
    public int SortOrder { get; init; }

    public bool IsArchived { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public required DateTimeOffset UpdatedAt { get; init; }
}
