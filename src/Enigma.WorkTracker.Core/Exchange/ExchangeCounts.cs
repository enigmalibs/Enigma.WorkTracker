namespace Enigma.WorkTracker.Core.Exchange;

/// <summary>A number of projects, topics, tasks and follow-ups.</summary>
/// <param name="Projects">The number of projects.</param>
/// <param name="Topics">The number of topics.</param>
/// <param name="Tasks">The number of tasks.</param>
/// <param name="FollowUps">The number of follow-ups.</param>
public readonly record struct ExchangeCounts(int Projects, int Topics, int Tasks, int FollowUps)
{
    /// <summary>Gets the four numbers added.</summary>
    public int Total => Projects + Topics + Tasks + FollowUps;
}
