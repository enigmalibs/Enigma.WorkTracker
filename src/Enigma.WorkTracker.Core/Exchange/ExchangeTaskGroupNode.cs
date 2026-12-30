namespace Enigma.WorkTracker.Core.Exchange;

/// <summary>The tasks of a topic.</summary>
public sealed class ExchangeTaskGroupNode : ExchangeGroupNode
{
    internal ExchangeTaskGroupNode(ExchangeTopicNode parent)
        : base(parent)
    {
    }
}
