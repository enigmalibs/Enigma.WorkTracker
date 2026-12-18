using System;

namespace Enigma.WorkTracker.Core.Domain;

/// <summary>Makes the ids of projects, topics, tasks and follow-ups.</summary>
public static class EntityId
{
    /// <summary>
    /// A new id for a project, topic, task or follow-up: a version 7 UUID (RFC 9562) whose 48 leading bits are
    /// <paramref name="timestamp"/> in Unix milliseconds and whose other bits are random. Like a ULID, such ids
    /// sort by creation time (their <c>D</c> text form too) and are unique across machines.
    /// </summary>
    /// <param name="timestamp">The creation time the id starts with.</param>
    public static Guid New(DateTimeOffset timestamp) => Guid.CreateVersion7(timestamp);
}
