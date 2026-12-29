using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using Enigma.Icons.Phosphor;
using Enigma.WorkTracker.Core.Exchange;
using Enigma.WorkTracker.Desktop.Presentation;

namespace Enigma.WorkTracker.Desktop.ViewModels.Exchange;

/// <summary>One row of the export or import tree: a checkbox over an <see cref="ExchangeNode"/>.</summary>
public sealed class ExchangeNodeViewModel : ObservableObject
{
    private readonly ExchangeNode _node;
    private readonly ExchangeNodeViewModel? _parent;
    private readonly Action _changed;

    /// <param name="node">The node of the tree.</param>
    /// <param name="parent">The row above, <see langword="null"/> for a project.</param>
    /// <param name="changed">Called after every change of the selection made through a row.</param>
    public ExchangeNodeViewModel(ExchangeNode node, ExchangeNodeViewModel? parent, Action changed)
    {
        ArgumentNullException.ThrowIfNull(node);
        _node = node;
        _parent = parent;
        _changed = changed;
        Children = [.. node.Children.Select(child => new ExchangeNodeViewModel(child, this, changed))];
        IsExpanded = node is ExchangeProjectNode;
        (Label, Caption, Icon) = Describe(node);
    }

    public IReadOnlyList<ExchangeNodeViewModel> Children { get; }

    /// <summary>The item's name or title, a project's or topic's suffixed " (archived)"; "Tasks" or "Timeline" for a group.</summary>
    public string Label { get; }

    /// <summary>What is under the row (a project's topics, a topic's tasks and follow-ups), or a task's status, or a follow-up's date.</summary>
    public string Caption { get; }

    public PhosphorIcon Icon { get; }

    /// <summary>The store already holds this item: an import replaces it.</summary>
    public bool Exists => _node.Exists;

    public bool IsExpanded { get; set => SetProperty(ref field, value); }

    /// <summary>
    /// <see langword="true"/> for the item and everything under it, <see langword="null"/> (a dash) for the item without
    /// everything under it, <see langword="false"/> when the item is left out. Setting it checks the item, everything
    /// under it and everything above it, or unchecks the item and everything under it.
    /// </summary>
    public bool? IsChecked
    {
        get => _node.CheckState;
        set
        {
            _node.SetChecked(value == true);
            Refresh();
            for (ExchangeNodeViewModel? ancestor = _parent; ancestor is not null; ancestor = ancestor._parent)
            {
                ancestor.OnPropertyChanged(nameof(IsChecked));
            }

            _changed();
        }
    }

    /// <summary>Raises <see cref="IsChecked"/> on this row and every row under it, after the tree changed underneath.</summary>
    public void Refresh()
    {
        OnPropertyChanged(nameof(IsChecked));
        foreach (ExchangeNodeViewModel child in Children)
        {
            child.Refresh();
        }
    }

    private static (string Label, string Caption, PhosphorIcon Icon) Describe(ExchangeNode node) => node switch
    {
        ExchangeProjectNode { Project: { } project } => (Archived(project.Name, project.IsArchived), ExchangeText.Count(node.Children.Count, "topic"), PhosphorIcon.Folder),
        ExchangeTopicNode { Topic: { } topic } => (Archived(topic.Name, topic.IsArchived), Contents(node), PhosphorIcon.Notebook),
        ExchangeTaskGroupNode => ("Tasks", node.Children.Count.ToString(CultureInfo.CurrentCulture), PhosphorIcon.ListChecks),
        ExchangeFollowUpGroupNode => ("Timeline", node.Children.Count.ToString(CultureInfo.CurrentCulture), PhosphorIcon.ClockCounterClockwise),
        ExchangeTaskNode { TaskItem: { } task } => (task.Title, DisplayText.Label(task.Status), KindIcons.IconOf(task.Kind)),
        ExchangeFollowUpNode { FollowUp: { } followUp } => (followUp.Title, followUp.OccurredAt.ToString("d", CultureInfo.CurrentCulture), KindIcons.IconOf(followUp.Kind)),
        _ => throw new ArgumentOutOfRangeException(nameof(node), node.GetType().Name, "Unknown kind of node."),
    };

    private static string Archived(string name, bool isArchived) => isArchived ? name + " (archived)" : name;

    /// <summary>What a topic holds: "Empty", "3 tasks", "1 follow-up" or both.</summary>
    private static string Contents(ExchangeNode topic)
    {
        int tasks = topic.Children.OfType<ExchangeTaskGroupNode>().Sum(group => group.Children.Count);
        int followUps = topic.Children.OfType<ExchangeFollowUpGroupNode>().Sum(group => group.Children.Count);
        return (tasks, followUps) switch
        {
            (0, 0) => "Empty",
            (_, 0) => ExchangeText.Count(tasks, "task"),
            (0, _) => ExchangeText.Count(followUps, "follow-up"),
            _ => $"{ExchangeText.Count(tasks, "task")} · {ExchangeText.Count(followUps, "follow-up")}",
        };
    }
}
