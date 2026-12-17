using System;
using System.Collections.Generic;
using System.Linq;

namespace Enigma.WorkTracker.Core.Reminders;

/// <summary>Narrows a list of reminders to one project, one topic or one tag. A null or blank member does not filter.</summary>
public sealed record ReminderFilter
{
    public Guid? ProjectId { get; init; }

    public Guid? TopicId { get; init; }

    /// <summary>One tag, compared after trim and lower-casing.</summary>
    public string? Tag { get; init; }

    public bool Matches(Reminder reminder)
    {
        ArgumentNullException.ThrowIfNull(reminder);

        string? tag = string.IsNullOrWhiteSpace(Tag) ? null : Tag.Trim().ToLowerInvariant();
        return (ProjectId is not { } projectId || reminder.ProjectId == projectId)
            && (TopicId is not { } topicId || reminder.TopicId == topicId)
            && (tag is null || reminder.Tags.Contains(tag, StringComparer.Ordinal));
    }

    /// <summary>The reminders that match, in their order.</summary>
    public IReadOnlyList<Reminder> Apply(IEnumerable<Reminder> reminders)
    {
        ArgumentNullException.ThrowIfNull(reminders);
        return [.. reminders.Where(Matches)];
    }
}
