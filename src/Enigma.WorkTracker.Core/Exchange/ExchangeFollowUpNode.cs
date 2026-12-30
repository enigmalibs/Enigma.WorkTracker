using Enigma.WorkTracker.Core.Domain;

namespace Enigma.WorkTracker.Core.Exchange;

/// <summary>A follow-up, under its topic's follow-up group.</summary>
public sealed class ExchangeFollowUpNode : ExchangeNode
{
    internal ExchangeFollowUpNode(ExchangeFollowUpGroupNode parent, FollowUp followUp, bool exists)
        : base(parent, exists)
    {
        FollowUp = followUp;
    }

    public FollowUp FollowUp { get; }
}
