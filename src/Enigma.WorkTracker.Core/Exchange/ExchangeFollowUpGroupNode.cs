namespace Enigma.WorkTracker.Core.Exchange;

/// <summary>The follow-ups (the timeline) of a topic.</summary>
public sealed class ExchangeFollowUpGroupNode : ExchangeGroupNode
{
    internal ExchangeFollowUpGroupNode(ExchangeTopicNode parent)
        : base(parent)
    {
    }
}
