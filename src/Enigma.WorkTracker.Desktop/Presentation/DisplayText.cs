using System;
using System.Globalization;
using Enigma.WorkTracker.Core.Domain;

namespace Enigma.WorkTracker.Desktop.Presentation;

/// <summary>English display labels of the domain enums and dates (a presentation concern, kept out of Core).</summary>
public static class DisplayText
{
    public static string Label(TaskItemStatus status) => status switch
    {
        TaskItemStatus.Idea => "Idea",
        TaskItemStatus.Todo => "To do",
        TaskItemStatus.InProgress => "In progress",
        TaskItemStatus.Waiting => "Waiting",
        TaskItemStatus.Blocked => "Blocked",
        TaskItemStatus.ToTest => "To test",
        TaskItemStatus.Done => "Done",
        TaskItemStatus.Cancelled => "Cancelled",
        _ => status.ToString(),
    };

    public static string Label(TaskPriority priority) => priority switch
    {
        TaskPriority.Low => "Low",
        TaskPriority.Normal => "Normal",
        TaskPriority.High => "High",
        TaskPriority.Urgent => "Urgent",
        _ => priority.ToString(),
    };

    public static string Label(ActivityKind kind) => kind switch
    {
        ActivityKind.General => "General",
        ActivityKind.Meeting => "Meeting",
        ActivityKind.PhoneCall => "Phone call",
        ActivityKind.Email => "Email",
        ActivityKind.Message => "Message",
        ActivityKind.ClientVisit => "Client visit",
        ActivityKind.Development => "Development",
        ActivityKind.Bug => "Bug",
        ActivityKind.Repair => "Repair",
        ActivityKind.Test => "Test",
        ActivityKind.Review => "Review",
        ActivityKind.Documentation => "Documentation",
        ActivityKind.Research => "Research",
        ActivityKind.Decision => "Decision",
        ActivityKind.Deployment => "Deployment",
        ActivityKind.Administrative => "Administrative",
        ActivityKind.Training => "Training",
        ActivityKind.Support => "Support",
        ActivityKind.Planning => "Planning",
        _ => kind.ToString(),
    };

    /// <summary><c>""</c> without a date, <c>Today</c>, <c>Tomorrow</c>, else the short date of the current culture.</summary>
    public static string DueLabel(DateOnly? due, DateOnly today)
    {
        if (due is not { } date)
        {
            return string.Empty;
        }

        if (date == today)
        {
            return "Today";
        }

        return date == today.AddDays(1) ? "Tomorrow" : date.ToString("d", CultureInfo.CurrentCulture);
    }
}
