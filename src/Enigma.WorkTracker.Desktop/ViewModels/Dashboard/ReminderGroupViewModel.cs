using System.Collections.Generic;
using Enigma.WorkTracker.Core.Reminders;

namespace Enigma.WorkTracker.Desktop.ViewModels.Dashboard;

/// <summary>The reminders of one severity.</summary>
public sealed class ReminderGroupViewModel
{
    public ReminderGroupViewModel(ReminderSeverity severity, IReadOnlyList<ReminderItemViewModel> items)
    {
        Severity = severity;
        Header = severity.ToString();
        Items = items;
    }

    public ReminderSeverity Severity { get; }

    /// <summary><c>Critical</c>, <c>High</c>, <c>Medium</c> or <c>Low</c>.</summary>
    public string Header { get; }

    public int Count => Items.Count;

    /// <summary><c>High (3)</c>.</summary>
    public string Title => $"{Header} ({Count})";

    public IReadOnlyList<ReminderItemViewModel> Items { get; }
}
