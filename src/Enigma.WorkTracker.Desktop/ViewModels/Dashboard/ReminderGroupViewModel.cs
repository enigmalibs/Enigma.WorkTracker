using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Enigma.WorkTracker.Core.Reminders;

namespace Enigma.WorkTracker.Desktop.ViewModels.Dashboard;

/// <summary>The reminders of one severity.</summary>
public sealed class ReminderGroupViewModel : ObservableObject
{
    private readonly Func<Reminder, ReminderItemViewModel> _createItem;

    public ReminderGroupViewModel(ReminderSeverity severity, IReadOnlyList<Reminder> reminders, Func<Reminder, ReminderItemViewModel> createItem)
    {
        _createItem = createItem;
        Severity = severity;
        Header = severity.ToString();
        Update(reminders);
    }

    public ReminderSeverity Severity { get; }

    /// <summary><c>Critical</c>, <c>High</c>, <c>Medium</c> or <c>Low</c>.</summary>
    public string Header { get; }

    public int Count => Items.Count;

    /// <summary><c>High (3)</c>.</summary>
    public string Title => $"{Header} ({Count})";

    public ObservableCollection<ReminderItemViewModel> Items { get; } = [];

    /// <summary>Takes what a reload or another filter gives; a task that stays keeps its row.</summary>
    public void Update(IReadOnlyList<Reminder> reminders)
    {
        int count = Count;
        Items.BringTo(reminders, item => item.Reminder.TaskId, reminder => reminder.TaskId, _createItem, (item, reminder) => item.Update(reminder));
        if (Count != count)
        {
            OnPropertyChanged(nameof(Count));
            OnPropertyChanged(nameof(Title));
        }
    }
}
