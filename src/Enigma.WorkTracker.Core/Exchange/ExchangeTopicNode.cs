using Enigma.WorkTracker.Core.Domain;

namespace Enigma.WorkTracker.Core.Exchange;

/// <summary>A topic, under its project.</summary>
public sealed class ExchangeTopicNode : ExchangeNode
{
    internal ExchangeTopicNode(ExchangeProjectNode parent, Topic topic, bool exists)
        : base(parent, exists)
    {
        Topic = topic;
    }

    public Topic Topic { get; }
}
