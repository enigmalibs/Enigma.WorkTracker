using System.Collections.Generic;
using System.Linq;

namespace Enigma.WorkTracker.Core.Exchange;

/// <summary>
/// One checkbox of an <see cref="ExchangeTree"/>, and whether it is part of the selection. The derived classes are
/// a project, a topic, a group of a topic's tasks or follow-ups, a task and a follow-up.
/// </summary>
public abstract class ExchangeNode
{
    private readonly List<ExchangeNode> _children = [];
    private bool _isIncluded = true;

    private protected ExchangeNode(ExchangeNode? parent, bool exists)
    {
        Parent = parent;
        Exists = exists;
        parent?._children.Add(this);
    }

    public ExchangeNode? Parent { get; }

    public IReadOnlyList<ExchangeNode> Children => _children;

    /// <summary>Gets a value indicating whether the store already holds this item (an import replaces it); never for a group.</summary>
    public bool Exists { get; }

    /// <summary>Gets a value indicating whether the item is selected.</summary>
    public virtual bool IsIncluded => _isIncluded;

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
