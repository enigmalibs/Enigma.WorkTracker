using System;

namespace Enigma.WorkTracker.Core.Domain;

/// <summary>The editable fields of a <see cref="FollowUp"/>; another <see cref="TopicId"/> moves the follow-up.</summary>
public sealed record FollowUpDraft
{
    public required Guid TopicId { get; init; }

    /// <summary>Local wall-clock time; the service truncates it according to <see cref="Precision"/>.</summary>
    public required DateTime OccurredAt { get; init; }

    public FollowUpDatePrecision Precision { get; init; } = FollowUpDatePrecision.Exact;

    /// <summary>What it is about; shown as an icon.</summary>
    public ActivityKind Kind { get; init; } = ActivityKind.General;

    public required string Title { get; init; }

    public string? Description { get; init; }
}
