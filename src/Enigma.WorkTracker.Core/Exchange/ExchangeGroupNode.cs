using System.Linq;

namespace Enigma.WorkTracker.Core.Exchange;

/// <summary>
/// The tasks or the follow-ups of a topic. It has no item of its own, so the store never holds it, and it is
/// selected exactly when one of its children is.
/// </summary>
public abstract class ExchangeGroupNode : ExchangeNode
{
    private protected ExchangeGroupNode(ExchangeTopicNode parent)
        : base(parent, exists: false)
    {
    }

    public sealed override bool IsIncluded => Children.Any(child => child.IsIncluded);
}
