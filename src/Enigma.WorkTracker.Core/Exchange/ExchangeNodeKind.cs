namespace Enigma.WorkTracker.Core.Exchange;

/// <summary>What a node of an <see cref="ExchangeTree"/> stands for.</summary>
public enum ExchangeNodeKind
{
    Project,
    Topic,

    /// <summary>The tasks of a topic; it has no item of its own.</summary>
    TaskGroup,

    /// <summary>The follow-ups (the timeline) of a topic; it has no item of its own.</summary>
    FollowUpGroup,
    Task,
    FollowUp,
}
