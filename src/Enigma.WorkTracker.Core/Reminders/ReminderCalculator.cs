using System;
using System.Collections.Generic;
using System.Linq;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Settings;

namespace Enigma.WorkTracker.Core.Reminders;

/// <summary>
/// The reminder rules: a pure function of the tasks, their topics and projects, today's date, the thresholds and
/// the local time zone. One reminder per open task (the first rule that matches). A task whose topic or project is
/// missing or archived produces none.
/// </summary>
public static class ReminderCalculator
{
    public static IReadOnlyList<Reminder> Calculate(
        IReadOnlyList<TaskItem> tasks,
        IReadOnlyList<Topic> topics,
        IReadOnlyList<Project> projects,
        DateOnly today,
        ReminderSettings settings,
        TimeZoneInfo timeZone)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        ArgumentNullException.ThrowIfNull(topics);
        ArgumentNullException.ThrowIfNull(projects);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(timeZone);

        // A hand-edited settings file may hold nonsense; a negative threshold would match nothing sensible.
        int dueSoonDays = Math.Max(0, settings.DueSoonDays);
        int waitingStaleDays = Math.Max(0, settings.WaitingStaleDays);

        Dictionary<Guid, Topic> topicsById = topics.ToDictionary(topic => topic.Id);
        Dictionary<Guid, Project> projectsById = projects.ToDictionary(project => project.Id);

        List<Reminder> reminders = [];
        foreach (TaskItem task in tasks.Where(task => !task.Status.IsClosed()))
        {
            if (!topicsById.TryGetValue(task.TopicId, out Topic? topic)
                || topic.IsArchived
                || !projectsById.TryGetValue(topic.ProjectId, out Project? project)
                || project.IsArchived)
            {
                continue;
            }

            if (ForTask(task, today, dueSoonDays, waitingStaleDays, timeZone) is { } rule)
            {
                reminders.Add(new Reminder(
                    rule.Kind,
                    rule.Severity,
                    task.Title,
                    rule.Detail,
                    rule.Date,
                    task.Id,
                    topic.Id,
                    project.Id,
                    project.Name,
                    topic.Name,
                    task.Tags,
                    task.Kind));
            }
        }

        return reminders
            .OrderBy(reminder => reminder.Severity)
            .ThenBy(reminder => reminder.Date is null)
            .ThenBy(reminder => reminder.Date)
            .ThenBy(reminder => reminder.Title, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static Rule? ForTask(TaskItem task, DateOnly today, int dueSoonDays, int waitingStaleDays, TimeZoneInfo timeZone)
    {
        DateOnly? due = task.DueDate;

        if (due < today)
        {
            int days = today.DayNumber - due.Value.DayNumber;
            return new Rule(ReminderKind.TaskOverdue, ReminderSeverity.Critical, $"Overdue by {Days(days)}", due);
        }

        if (due == today)
        {
            return new Rule(ReminderKind.TaskDueToday, ReminderSeverity.High, "Due today", due);
        }

        if (task.Status == TaskItemStatus.Blocked)
        {
            return new Rule(ReminderKind.TaskBlocked, ReminderSeverity.High, "Blocked", due);
        }

        if (due is { } soon && soon.DayNumber - today.DayNumber <= dueSoonDays)
        {
            int days = soon.DayNumber - today.DayNumber;
            return new Rule(ReminderKind.TaskDueSoon, ReminderSeverity.Medium, days == 1 ? "Due tomorrow" : $"Due in {days} days", due);
        }

        if (task.Status == TaskItemStatus.Idea)
        {
            return null;   // An idea is reminded only for its due date.
        }

        if (task.Priority == TaskPriority.Urgent)
        {
            return new Rule(ReminderKind.TaskHighPriority, ReminderSeverity.High, "Urgent", due);
        }

        if (task.Priority == TaskPriority.High)
        {
            return new Rule(ReminderKind.TaskHighPriority, ReminderSeverity.Medium, "High priority", due);
        }

        if (task.Status == TaskItemStatus.ToTest)
        {
            return new Rule(ReminderKind.TaskToTest, ReminderSeverity.Medium, "Ready to test", due);
        }

        if (task.Status == TaskItemStatus.Waiting)
        {
            DateOnly lastChange = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(task.UpdatedAt, timeZone).DateTime);
            int waited = today.DayNumber - lastChange.DayNumber;
            if (waited >= waitingStaleDays)
            {
                return new Rule(ReminderKind.TaskWaitingStale, ReminderSeverity.Low, $"Waiting for {Days(waited)}", null);
            }
        }

        return null;
    }

    private static string Days(int days) => days == 1 ? "1 day" : $"{days} days";

    private sealed record Rule(ReminderKind Kind, ReminderSeverity Severity, string Detail, DateOnly? Date);
}
