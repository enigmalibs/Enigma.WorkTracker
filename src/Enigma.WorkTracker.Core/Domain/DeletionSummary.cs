namespace Enigma.WorkTracker.Core.Domain;

/// <summary>What a cascading deletion removed: topics, tasks and follow-ups.</summary>
public sealed record DeletionSummary(int Topics, int Tasks, int FollowUps);
