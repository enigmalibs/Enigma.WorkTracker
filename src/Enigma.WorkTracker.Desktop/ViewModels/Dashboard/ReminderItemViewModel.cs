using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Icons.Phosphor;
using Enigma.WorkTracker.Core.Reminders;
using Enigma.WorkTracker.Desktop.Presentation;

namespace Enigma.WorkTracker.Desktop.ViewModels.Dashboard;

/// <summary>One reminder of the Dashboard.</summary>
public sealed class ReminderItemViewModel : ObservableObject
{
    public ReminderItemViewModel(Reminder reminder, Func<Reminder, Task> open, Func<Reminder, Task> complete, Action<Reminder> openTopic)
    {
        ArgumentNullException.ThrowIfNull(reminder);
        ArgumentNullException.ThrowIfNull(open);
        ArgumentNullException.ThrowIfNull(complete);
        ArgumentNullException.ThrowIfNull(openTopic);

        Reminder = reminder;
        OpenCommand = new AsyncRelayCommand(() => open(Reminder));
        CompleteCommand = new AsyncRelayCommand(() => complete(Reminder));
        OpenTopicCommand = new RelayCommand(() => openTopic(Reminder));
    }

    public Reminder Reminder { get; private set; }

    public ReminderKind Kind => Reminder.Kind;

    public ReminderSeverity Severity => Reminder.Severity;

    public bool IsCritical => Severity == ReminderSeverity.Critical;

    public bool IsHigh => Severity == ReminderSeverity.High;

    public string Title => Reminder.Title;

    public string Detail => Reminder.Detail;

    public string DateLabel => Reminder.Date?.ToString("d", CultureInfo.CurrentCulture) ?? string.Empty;

    public bool HasDate => DateLabel.Length > 0;

    /// <summary>Where the task lives: <c>Project › Topic</c>.</summary>
    public string Location => $"{Reminder.ProjectName} › {Reminder.TopicName}";

    public string OpenTopicAutomationName => $"Open {Location}";

    public IReadOnlyList<string> Tags => Reminder.Tags;

    public bool HasTags => Tags.Count > 0;

    /// <summary>The icon of the task's kind (a meeting, a phone call, …), coloured by the severity in the view.</summary>
    public PhosphorIcon Icon => KindIcons.IconOf(Reminder.TaskKind);

    /// <summary>The name of the task's kind, for the icon's tooltip and screen readers.</summary>
    public string KindLabel => DisplayText.Label(Reminder.TaskKind);

    /// <summary>Opens the task in its editor.</summary>
    public AsyncRelayCommand OpenCommand { get; }

    /// <summary>Marks the task as done.</summary>
    public AsyncRelayCommand CompleteCommand { get; }

    /// <summary>Opens the task's topic on the Projects page.</summary>
    public RelayCommand OpenTopicCommand { get; }

    /// <summary>Takes what a reload read for the same task.</summary>
    public void Update(Reminder reminder)
    {
        ArgumentNullException.ThrowIfNull(reminder);

        // A record compares its lists by reference, and every reload reads new ones.
        if (reminder with { Tags = Reminder.Tags } == Reminder && reminder.Tags.SequenceEqual(Reminder.Tags))
        {
            return;
        }

        Reminder = reminder;

        // Every text of the row comes from it.
        OnPropertyChanged(string.Empty);
    }
}
