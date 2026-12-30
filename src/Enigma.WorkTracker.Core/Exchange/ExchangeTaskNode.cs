using Enigma.WorkTracker.Core.Domain;

namespace Enigma.WorkTracker.Core.Exchange;

/// <summary>A task, under its topic's task group.</summary>
public sealed class ExchangeTaskNode : ExchangeNode
{
    internal ExchangeTaskNode(ExchangeTaskGroupNode parent, TaskItem taskItem, bool exists)
        : base(parent, exists)
    {
        TaskItem = taskItem;
    }

    public TaskItem TaskItem { get; }
}
