using Enigma.WorkTracker.Core.Domain;

namespace Enigma.WorkTracker.Core.Exchange;

/// <summary>A project of the tree: a root.</summary>
public sealed class ExchangeProjectNode : ExchangeNode
{
    internal ExchangeProjectNode(Project project, bool exists)
        : base(null, exists)
    {
        Project = project;
    }

    public Project Project { get; }
}
