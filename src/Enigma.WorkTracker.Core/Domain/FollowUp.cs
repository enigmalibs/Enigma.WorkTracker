using System;

namespace Enigma.WorkTracker.Core.Domain;

/// <summary>Something that happened in a topic: a call, a meeting, a decision, a note.</summary>
public sealed record FollowUp
{
    public required Guid Id { get; init; }

    public required Guid TopicId { get; init; }

    /// <summary>
    /// When it happened, as local wall-clock time (<see cref="DateTimeKind.Unspecified"/>): the time the
    /// user means, not a UTC instant. <see cref="Precision"/> says how much of it is known.
    /// </summary>
    public required DateTime OccurredAt { get; init; }

    public FollowUpDatePrecision Precision { get; init; } = FollowUpDatePrecision.Exact;

    /// <summary>What it is about; shown as an icon.</summary>
    public ActivityKind Kind { get; init; } = ActivityKind.General;

    public required string Title { get; init; }

    /// <summary>Markdown, from one sentence to a full meeting summary.</summary>
    public string? Description { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public required DateTimeOffset UpdatedAt { get; init; }
}
