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
        IsExpanded = node.Kind == ExchangeNodeKind.Project;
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

    private static (string Label, string Caption, PhosphorIcon Icon) Describe(ExchangeNode node)
    {
        static string Archived(string name, bool isArchived) => isArchived ? name + " (archived)" : name;

        switch (node.Kind)
        {
            case ExchangeNodeKind.Project:
                return (Archived(node.Project!.Name, node.Project.IsArchived), ExchangeText.Count(node.Children.Count, "topic"), PhosphorIcon.Folder);
            case ExchangeNodeKind.Topic:
            {
                int tasks = node.Children.Where(g => g.Kind == ExchangeNodeKind.TaskGroup).Sum(g => g.Children.Count);
                int followUps = node.Children.Where(g => g.Kind == ExchangeNodeKind.FollowUpGroup).Sum(g => g.Children.Count);
                string caption = (tasks, followUps) switch
                {
                    (0, 0) => "Empty",
                    (_, 0) => ExchangeText.Count(tasks, "task"),
                    (0, _) => ExchangeText.Count(followUps, "follow-up"),
                    _ => $"{ExchangeText.Count(tasks, "task")} · {ExchangeText.Count(followUps, "follow-up")}",
                };
                return (Archived(node.Topic!.Name, node.Topic.IsArchived), caption, PhosphorIcon.Notebook);
            }

            case ExchangeNodeKind.TaskGroup:
                return ("Tasks", node.Children.Count.ToString(CultureInfo.CurrentCulture), PhosphorIcon.ListChecks);
            case ExchangeNodeKind.FollowUpGroup:
                return ("Timeline", node.Children.Count.ToString(CultureInfo.CurrentCulture), PhosphorIcon.ClockCounterClockwise);
            case ExchangeNodeKind.Task:
                return (node.TaskItem!.Title, DisplayText.Label(node.TaskItem.Status), KindIcons.IconOf(node.TaskItem.Kind));
            default:
                return (node.FollowUp!.Title, node.FollowUp.OccurredAt.ToString("d", CultureInfo.CurrentCulture), KindIcons.IconOf(node.FollowUp.Kind));
        }
    }
}
