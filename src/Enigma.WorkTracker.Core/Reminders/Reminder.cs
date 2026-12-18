using System;
using System.Collections.Generic;
using Enigma.WorkTracker.Core.Domain;

namespace Enigma.WorkTracker.Core.Reminders;

/// <summary>Why a task needs attention. The order of the kinds is the order the rules are tried in.</summary>
public enum ReminderKind
{
    TaskOverdue,
    TaskDueToday,
    TaskBlocked,
    TaskDueSoon,
    TaskHighPriority,
    TaskToTest,
    TaskWaitingStale,
}

/// <summary>How urgent a reminder is; <see cref="Critical"/> sorts first.</summary>
public enum ReminderSeverity
{
    Critical,
    High,
    Medium,
    Low,
}

/// <summary>Something that needs attention, computed from a task; never stored.</summary>
/// <param name="Kind">The rule that produced it.</param>
/// <param name="Severity">How urgent it is.</param>
/// <param name="Title">The task's title.</param>
/// <param name="Detail">A short English explanation, e.g. <c>Overdue by 3 days</c>.</param>
/// <param name="Date">The date the reminder is about (the due date), if any.</param>
/// <param name="TaskId">The task.</param>
/// <param name="TopicId">The topic of the task.</param>
/// <param name="ProjectId">The project of the topic.</param>
/// <param name="ProjectName">The name of the project.</param>
/// <param name="TopicName">The name of the topic.</param>
/// <param name="Tags">The tags of the task.</param>
/// <param name="TaskKind">The kind of the task, e.g. a meeting or a phone call.</param>
public sealed record Reminder(
    ReminderKind Kind,
    ReminderSeverity Severity,
    string Title,
    string Detail,
    DateOnly? Date,
    Guid TaskId,
    Guid TopicId,
    Guid ProjectId,
    string ProjectName,
    string TopicName,
    IReadOnlyList<string> Tags,
    ActivityKind TaskKind);
