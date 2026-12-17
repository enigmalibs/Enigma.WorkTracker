namespace Enigma.WorkTracker.Core.Domain;

/// <summary>The editable fields of a <see cref="Project"/>.</summary>
public sealed record ProjectDraft
{
    public required string Name { get; init; }

    public string? Description { get; init; }

    public bool IsArchived { get; init; }
}
