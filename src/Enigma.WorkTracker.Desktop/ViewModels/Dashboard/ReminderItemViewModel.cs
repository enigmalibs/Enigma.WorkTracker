using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using Enigma.WorkTracker.Core.Reminders;
using Enigma.Icons.Phosphor;

namespace Enigma.WorkTracker.Desktop.ViewModels.Dashboard;

/// <summary>One reminder of the Dashboard.</summary>
public sealed class ReminderItemViewModel
{
    public ReminderItemViewModel(Reminder reminder, Func<Reminder, Task> open, Func<Reminder, Task> complete, Action<Reminder> openTopic)
    {
        ArgumentNullException.ThrowIfNull(reminder);
        ArgumentNullException.ThrowIfNull(open);
        ArgumentNullException.ThrowIfNull(complete);
        ArgumentNullException.ThrowIfNull(openTopic);

        Reminder = reminder;
        DateLabel = reminder.Date?.ToString("d", CultureInfo.CurrentCulture) ?? string.Empty;
        Location = $"{reminder.ProjectName} › {reminder.TopicName}";
        Icon = reminder.Kind switch
        {
            ReminderKind.TaskOverdue => PhosphorIcon.WarningCircle,
            ReminderKind.TaskDueToday or ReminderKind.TaskDueSoon => PhosphorIcon.CalendarBlank,
            ReminderKind.TaskBlocked => PhosphorIcon.Prohibit,
            ReminderKind.TaskHighPriority => PhosphorIcon.Flag,
            ReminderKind.TaskToTest => PhosphorIcon.Flask,
            ReminderKind.TaskWaitingStale => PhosphorIcon.HourglassMedium,
            _ => PhosphorIcon.Bell,
        };
        OpenCommand = new AsyncRelayCommand(() => open(reminder));
        CompleteCommand = new AsyncRelayCommand(() => complete(reminder));
        OpenTopicCommand = new RelayCommand(() => openTopic(reminder));
    }

    public Reminder Reminder { get; }

    public ReminderKind Kind => Reminder.Kind;

    public ReminderSeverity Severity => Reminder.Severity;

    public bool IsCritical => Severity == ReminderSeverity.Critical;

    public bool IsHigh => Severity == ReminderSeverity.High;

    public string Title => Reminder.Title;

    public string Detail => Reminder.Detail;

    public string DateLabel { get; }

    public bool HasDate => DateLabel.Length > 0;

    /// <summary>Where the task lives: <c>Project › Topic</c>.</summary>
    public string Location { get; }

    public string OpenTopicAutomationName => $"Open {Location}";

    public IReadOnlyList<string> Tags => Reminder.Tags;

    public bool HasTags => Tags.Count > 0;

    public PhosphorIcon Icon { get; }

    /// <summary>Opens the task in its editor.</summary>
    public AsyncRelayCommand OpenCommand { get; }

    /// <summary>Marks the task as done.</summary>
    public AsyncRelayCommand CompleteCommand { get; }

    /// <summary>Opens the task's topic on the Projects page.</summary>
    public RelayCommand OpenTopicCommand { get; }
}
