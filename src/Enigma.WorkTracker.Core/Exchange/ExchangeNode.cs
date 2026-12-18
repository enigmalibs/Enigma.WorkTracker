using System.Collections.Generic;
using System.Linq;
using Enigma.WorkTracker.Core.Domain;

namespace Enigma.WorkTracker.Core.Exchange;

/// <summary>
/// One checkbox of an <see cref="ExchangeTree"/>: a project, a topic, a group of a topic's tasks or follow-ups, a
/// task or a follow-up, and whether it is part of the selection.
/// </summary>
public sealed class ExchangeNode
{
    private readonly List<ExchangeNode> _children = [];
    private bool _isIncluded = true;

    internal ExchangeNode(ExchangeNodeKind kind, ExchangeNode? parent, bool exists)
    {
        Kind = kind;
        Parent = parent;
        Exists = exists;
        parent?._children.Add(this);
    }

    public ExchangeNodeKind Kind { get; }

    public ExchangeNode? Parent { get; }

    public IReadOnlyList<ExchangeNode> Children => _children;

    /// <summary>Gets the project, for a <see cref="ExchangeNodeKind.Project"/> node.</summary>
    public Project? Project { get; init; }

    /// <summary>Gets the topic, for a <see cref="ExchangeNodeKind.Topic"/> node.</summary>
    public Topic? Topic { get; init; }

    /// <summary>Gets the task, for a <see cref="ExchangeNodeKind.Task"/> node.</summary>
    public TaskItem? TaskItem { get; init; }

    /// <summary>Gets the follow-up, for a <see cref="ExchangeNodeKind.FollowUp"/> node.</summary>
    public FollowUp? FollowUp { get; init; }

    /// <summary>Gets a value indicating whether the store already holds this item (an import replaces it); never for a group.</summary>
    public bool Exists { get; }

    /// <summary>Gets a value indicating whether the item is a group, which has no item of its own.</summary>
    public bool IsGroup => Kind is ExchangeNodeKind.TaskGroup or ExchangeNodeKind.FollowUpGroup;

    /// <summary>
    /// Gets a value indicating whether the item is selected. A group is selected exactly when one of its children is.
    /// </summary>
    public bool IsIncluded => IsGroup ? _children.Any(c => c.IsIncluded) : _isIncluded;

    /// <summary>
    /// Gets the checkbox: <see langword="true"/> for the item and everything under it, <see langword="null"/> (a dash)
    /// for the item but not everything under it, <see langword="false"/> when the item is not selected.
    /// </summary>
    public bool? CheckState => !IsIncluded ? false : _children.All(c => c.CheckState == true) ? true : null;

    /// <summary>
    /// Checks the node, everything under it and every node above it (an item never goes without its parents), or
    /// unchecks the node and everything under it.
    /// </summary>
    public void SetChecked(bool isChecked)
    {
        SetSubtree(isChecked);
        if (isChecked)
        {
            for (ExchangeNode? ancestor = Parent; ancestor is not null; ancestor = ancestor.Parent)
            {
                ancestor._isIncluded = true;
            }
        }
    }

    private void SetSubtree(bool isChecked)
    {
        _isIncluded = isChecked;
        foreach (ExchangeNode child in _children)
        {
            child.SetSubtree(isChecked);
        }
    }
}
