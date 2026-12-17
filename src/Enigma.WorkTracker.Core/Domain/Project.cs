using System;

namespace Enigma.WorkTracker.Core.Domain;

/// <summary>A body of work that groups topics.</summary>
public sealed record Project
{
    public required Guid Id { get; init; }

    public required string Name { get; init; }

    /// <summary>Markdown.</summary>
    public string? Description { get; init; }

    /// <summary>The position among the projects, from 0.</summary>
    public int SortOrder { get; init; }

    public bool IsArchived { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public required DateTimeOffset UpdatedAt { get; init; }
}
